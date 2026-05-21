using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatform.Infrastructure.Messaging
{
    public class OutboxProcessor(
        IServiceScopeFactory scopeFactory,
        IEventPublisher eventPublisher,
        ILogger<OutboxProcessor> logger,
        IOptions<KafkaSettings> kafkaOptions) : BackgroundService
    {
        private readonly string _topic = kafkaOptions.Value.TradesTopic;
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private const int BatchSize = 10;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Outbox processor started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessBatchAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Outbox processor encountered an error");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }

        private async Task ProcessBatchAsync(CancellationToken ct)
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();

            var events = await db.OutboxEvents
                .Where(e => e.ProcessedAt == null)
                .OrderBy(e => e.CreatedAt)
                .Take(BatchSize)
                .ToListAsync(ct);

            if (events.Count == 0) return;

            logger.LogInformation("Processing {Count} outbox events", events.Count);

            foreach (var evt in events)
            {
                await eventPublisher.PublishAsync(_topic, evt.EventType, evt.Payload);
                evt.ProcessedAt = DateTime.UtcNow;
                logger.LogInformation("Outbox event {EventId} ({EventType}) published", evt.Id, evt.EventType);
            }

            await db.SaveChangesAsync(ct);
            logger.LogInformation("Outbox batch of {Count} events committed", events.Count);
        }
    }
}
