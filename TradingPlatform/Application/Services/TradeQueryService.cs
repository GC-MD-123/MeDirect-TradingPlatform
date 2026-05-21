using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Extensions;
using TradingPlatform.Infrastructure.Correlation;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatform.Application.Services
{
    public class TradeQueryService(
        ReadOnlyTradingDbContext db,
        ILogger<TradeQueryService> logger,
        ICacheService cacheService,
        ICorrelationIdContext correlationIdContext,
        ICurrentUserContext currentUser) : ITradeQueryService
    {
        public async Task<TradeResult?> GetByIdAsync(Guid id)
        {
            var correlationId = correlationIdContext.CorrelationId;

            logger.LogInformation("Fetching trade {CorrelationId} {TradeId} from cache", correlationId, id);
            var cached = await cacheService.GetAsync(id.ToString());
            if (cached is not null)
            {
                var cachedTrade = JsonSerializer.Deserialize<TradeResult>(cached)!;
                if (!currentUser.CanAccess(cachedTrade.ClientId))
                    return null;
                logger.LogInformation("Cache hit {CorrelationId} {TradeId}", correlationId, id);
                return cachedTrade;
            }

            logger.LogInformation("Cache miss {CorrelationId} {TradeId}, querying DB", correlationId, id);
            var trade = await db.Trades
                .Where(t => t.Id == id)
                .ApplyClientFilter(currentUser, t => t.ClientId)
                .FirstOrDefaultAsync();

            if (trade is null)
            {
                logger.LogInformation("Trade {CorrelationId} {TradeId} not found in DB", correlationId, id);
                return null;
            }

            logger.LogInformation("Trade {CorrelationId} {TradeId} found in DB, caching result", correlationId, id);
            var result = TradeResult.FromEntity(trade);
            await cacheService.SetAsync(id.ToString(), JsonSerializer.Serialize(result));
            return result;
        }

        public async Task<PagedResult<TradeResult>> GetAllAsync(PaginationParams pagination)
        {
            var correlationId = correlationIdContext.CorrelationId;

            logger.LogInformation("Fetching trades {CorrelationId} page {Page} size {PageSize}", correlationId, pagination.PageNumber, pagination.PageSize);

            var query = db.Trades.ApplyClientFilter(currentUser, t => t.ClientId);

            var totalCount = await query.CountAsync();
            var trades = await query
                .OrderBy(t => t.ExecutedAt)
                .ApplyPagination(pagination)
                .ToListAsync();

            logger.LogInformation("Returning {Count}/{Total} trades {CorrelationId}", trades.Count, totalCount, correlationId);

            return new PagedResult<TradeResult>
            {
                Items = trades.Select(TradeResult.FromEntity).ToList(),
                Page = pagination.PageNumber,
                PageSize = pagination.PageSize,
                TotalCount = totalCount
            };
        }
    }
}
