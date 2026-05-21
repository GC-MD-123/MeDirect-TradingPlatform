using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Database;
using TradingPlatform.Infrastructure.Messaging;

namespace TradingPlatformTests.Infrastructure.Messaging
{
    [TestFixture]
    public class OutboxProcessorTests
    {
        private TradingDbContext _db = null!;
        private IEventPublisher _eventPublisher = null!;
        private IServiceScopeFactory _scopeFactory = null!;
        private OutboxProcessor _sut = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<TradingDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _db = new TradingDbContext(options);

            var services = new ServiceCollection();
            services.AddSingleton(_db);
            _scopeFactory = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();

            _eventPublisher = Substitute.For<IEventPublisher>();

            _sut = new OutboxProcessor(
                _scopeFactory,
                _eventPublisher,
                Substitute.For<ILogger<OutboxProcessor>>(),
                Options.Create(new KafkaSettings()));
        }

        [TearDown]
        public void TearDown()
        {
            _sut.Dispose();
            _db.Dispose();
        }

        private const int BatchSettleMs = 100;

        private OutboxEvent UnprocessedEvent(string eventType = "TradeExecuted") => new()
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Payload = """{"tradeId":"test"}""",
            CreatedAt = DateTime.UtcNow,
            ProcessedAt = null
        };

        private async Task RunOneBatchAsync()
        {
            using var cts = new CancellationTokenSource();
            await _sut.StartAsync(cts.Token);
            await Task.Delay(BatchSettleMs);
            await _sut.StopAsync(CancellationToken.None);
        }

        [Test]
        public async Task No_unprocessed_events_publishes_nothing()
        {
            await RunOneBatchAsync();

            await _eventPublisher.DidNotReceive()
                .PublishAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        public async Task Unprocessed_event_is_published_to_kafka()
        {
            _db.OutboxEvents.Add(UnprocessedEvent());
            await _db.SaveChangesAsync();

            await RunOneBatchAsync();

            await _eventPublisher.Received(1)
                .PublishAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        public async Task Unprocessed_event_is_published_with_correct_event_type()
        {
            _db.OutboxEvents.Add(UnprocessedEvent("TradeExecuted"));
            await _db.SaveChangesAsync();

            await RunOneBatchAsync();

            await _eventPublisher.Received(1)
                .PublishAsync(Arg.Any<string>(), "TradeExecuted", Arg.Any<string>());
        }

        [Test]
        public async Task Processed_at_is_set_after_publishing()
        {
            var evt = UnprocessedEvent();
            _db.OutboxEvents.Add(evt);
            await _db.SaveChangesAsync();

            await RunOneBatchAsync();

            var updated = await _db.OutboxEvents.FindAsync(evt.Id);
            Assert.That(updated!.ProcessedAt, Is.Not.Null);
        }

        [Test]
        public async Task Already_processed_event_is_not_published_again()
        {
            _db.OutboxEvents.Add(new OutboxEvent
            {
                Id = Guid.NewGuid(),
                EventType = "TradeExecuted",
                Payload = "{}",
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                ProcessedAt = DateTime.UtcNow.AddMinutes(-5)
            });
            await _db.SaveChangesAsync();

            await RunOneBatchAsync();

            await _eventPublisher.DidNotReceive()
                .PublishAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        public async Task Multiple_unprocessed_events_are_all_published()
        {
            _db.OutboxEvents.AddRange(UnprocessedEvent(), UnprocessedEvent(), UnprocessedEvent());
            await _db.SaveChangesAsync();

            await RunOneBatchAsync();

            await _eventPublisher.Received(3)
                .PublishAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }
    }
}
