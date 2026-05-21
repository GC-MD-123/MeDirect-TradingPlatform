using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Exceptions;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Correlation;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatform.Application.Services
{
    public class TradeCommandService(
        TradingDbContext db,
        ILogger<TradeCommandService> logger,
        IValidator<ExecuteTradeRequest> validator,
        ICacheService cacheService,
        ICorrelationIdContext correlationIdContext,
        IDistributedLockService distributedLock,
        ICurrentUserContext currentUser,
        IInstrumentQueryService instrumentQueryService) : ITradeCommandService
    {
        private const string IdempotencyCachePrefix = "idempotency:";
        private const string TradeExecutedEvent = "TradeExecuted";

        public async Task<TradeResult> ExecuteTradeAsync(ExecuteTradeRequest request)
        {
            var correlationId = correlationIdContext.CorrelationId;

            logger.LogInformation("Validating trade request {CorrelationId}", correlationId);
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                var errors = validation.Errors.Select(e => e.ErrorMessage).ToList();
                logger.LogWarning("Validation failed {CorrelationId}: {Errors}", correlationId, string.Join(", ", errors));
                throw new ValidationException<Trade>(errors);
            }

            logger.LogInformation("Checking instrument validity {Symbol} {AssetClass} {CorrelationId}", request.Symbol, request.AssetClass, correlationId);
            if (!await instrumentQueryService.IsValidAsync(request.Symbol, request.AssetClass))
            {
                logger.LogWarning("Unsupported instrument {Symbol} for {AssetClass} {CorrelationId}", request.Symbol, request.AssetClass, correlationId);
                throw new ValidationException<Trade>(
                    [$"Symbol '{request.Symbol}' is not a supported instrument for {request.AssetClass}."]);
            }

            var requestHash = ComputeHash(request);

            logger.LogInformation("Checking idempotency cache {CorrelationId}", correlationId);
            var cached = await cacheService.GetAsync($"{IdempotencyCachePrefix}{correlationId}");
            if (cached is not null)
            {
                logger.LogInformation("Idempotency cache hit {CorrelationId}, returning cached result", correlationId);
                return JsonSerializer.Deserialize<TradeResult>(cached)!;
            }

            logger.LogInformation("Acquiring distributed lock {CorrelationId}", correlationId);
            await using var _ = await distributedLock.AcquireAsync(
                $"trade:lock:{correlationId}", expiry: TimeSpan.FromSeconds(30));
            logger.LogInformation("Lock acquired {CorrelationId}", correlationId);

            logger.LogInformation("Checking idempotency record in DB {CorrelationId}", correlationId);
            var existing = await db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.CorrelationId == correlationId);

            if (existing is not null)
            {
                if (existing.RequestHash != requestHash)
                {
                    logger.LogWarning("Idempotency conflict {CorrelationId}: hash mismatch", correlationId);
                    throw new IdempotencyConflictException(correlationId);
                }

                logger.LogInformation("Idempotency DB hit {CorrelationId}, warming cache and returning", correlationId);
                await cacheService.SetAsync($"{IdempotencyCachePrefix}{correlationId}", existing.ResponseBody);
                return JsonSerializer.Deserialize<TradeResult>(existing.ResponseBody)!;
            }

            logger.LogInformation("No existing record found, executing trade {CorrelationId}", correlationId);

            var clientId = currentUser.ClientId;

            var executedAt = DateTime.UtcNow;
            var trade = new Trade
            {
                Id             = Guid.NewGuid(),
                CorrelationId  = correlationId,
                Symbol         = request.Symbol,
                AssetClass     = request.AssetClass,
                Side           = request.Side,
                Quantity       = request.Quantity,
                Price          = request.Price,
                Currency       = request.Currency,
                Notional       = request.Quantity * request.Price,
                ClientId       = clientId,
                ExecutedAt     = executedAt,
                SettlementDate = executedAt.Date.AddDays(2),
                Status         = TradeStatus.Executed
            };

            var result = TradeResult.FromEntity(trade);
            var serialisedResult = JsonSerializer.Serialize(result);

            var outboxEvent = new OutboxEvent
            {
                Id = Guid.NewGuid(),
                EventType = TradeExecutedEvent,
                Payload = JsonSerializer.Serialize(trade),
                CreatedAt = DateTime.UtcNow
            };

            var idempotencyRecord = new IdempotencyRecord
            {
                CorrelationId = correlationId,
                RequestHash = requestHash,
                ResponseBody = serialisedResult,
                CreatedAt = DateTime.UtcNow
            };

            db.Trades.Add(trade);
            db.OutboxEvents.Add(outboxEvent);
            db.IdempotencyRecords.Add(idempotencyRecord);

            try
            {
                logger.LogInformation("Persisting trade {CorrelationId} {TradeId} with outbox event and idempotency record", correlationId, trade.Id);
                await db.SaveChangesAsync();
                logger.LogInformation("Trade {CorrelationId} {TradeId} persisted to DB", correlationId, trade.Id);
            }
            catch (DbUpdateException)
            {
                logger.LogWarning("DB conflict {CorrelationId}", correlationId);
                var conflicting = await db.IdempotencyRecords
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.CorrelationId == correlationId);

                if (conflicting is not null)
                {
                    if (conflicting.RequestHash != requestHash)
                        throw new IdempotencyConflictException(correlationId);
                    return JsonSerializer.Deserialize<TradeResult>(conflicting.ResponseBody)!;
                }
                throw;
            }

            logger.LogInformation("Caching idempotency result {CorrelationId}", correlationId);
            await cacheService.SetAsync($"{IdempotencyCachePrefix}{correlationId}", serialisedResult);

            logger.LogInformation("Trade {CorrelationId} {TradeId} executed for client {ClientId}", correlationId, trade.Id, trade.ClientId);
            return result;
        }

        private static string ComputeHash(ExecuteTradeRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
            return Convert.ToHexString(hash);
        }
    }
}
