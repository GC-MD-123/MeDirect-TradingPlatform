using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Exceptions;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Application.Services;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Correlation;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatformTests.Application.Services
{
    [TestFixture]
    public class TradeCommandServiceTests
    {
        private TradingDbContext _db = null!;
        private IValidator<ExecuteTradeRequest> _validator = null!;
        private ICacheService _cacheService = null!;
        private ICorrelationIdContext _correlationIdContext = null!;
        private IDistributedLockService _distributedLock = null!;
        private ICurrentUserContext _currentUserContext = null!;
        private IInstrumentQueryService _instrumentService = null!;
        private TradeCommandService _sut = null!;

        private static readonly Guid TestCorrelationId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<TradingDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _db = new TradingDbContext(options);

            _validator = Substitute.For<IValidator<ExecuteTradeRequest>>();
            _cacheService = Substitute.For<ICacheService>();
            _correlationIdContext = Substitute.For<ICorrelationIdContext>();
            _distributedLock = Substitute.For<IDistributedLockService>();
            _currentUserContext = Substitute.For<ICurrentUserContext>();
            _currentUserContext.ClientId.Returns(string.Empty);
            _instrumentService = Substitute.For<IInstrumentQueryService>();
            _instrumentService.IsValidAsync(Arg.Any<string>(), Arg.Any<AssetClass>())
                .Returns(true);

            _correlationIdContext.CorrelationId.Returns(TestCorrelationId);

            var lockHandle = Substitute.For<IAsyncDisposable>();
            lockHandle.DisposeAsync().Returns(ValueTask.CompletedTask);
            _distributedLock.AcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>())
                .Returns(Task.FromResult(lockHandle));

            _sut = new TradeCommandService(
                _db,
                Substitute.For<ILogger<TradeCommandService>>(),
                _validator,
                _cacheService,
                _correlationIdContext,
                _distributedLock,
                _currentUserContext,
                _instrumentService);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        private static ExecuteTradeRequest ValidRequest() =>
            new(100m, 50.25m)
            {
                Symbol     = "EURUSD",
                Side       = TradeSide.Buy,
                Currency   = "USD",
                AssetClass = AssetClass.FX
            };

        private void SetupValidatorPasses() =>
            _validator.Validate(Arg.Any<ExecuteTradeRequest>())
                .Returns(new ValidationResult());

        private void SetupValidatorFails(string error) =>
            _validator.Validate(Arg.Any<ExecuteTradeRequest>())
                .Returns(new ValidationResult([new ValidationFailure("Symbol", error)]));

        private static string ComputeHash(ExecuteTradeRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        }

        [Test]
        public void Validation_failure_throws_ValidationException()
        {
            SetupValidatorFails("Symbol is required");

            Assert.ThrowsAsync<ValidationException<Trade>>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));
        }

        [Test]
        public void Validation_failure_exception_carries_entity_name()
        {
            SetupValidatorFails("Symbol is required");

            var ex = Assert.ThrowsAsync<ValidationException<Trade>>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));

            Assert.That(ex!.Entity, Is.EqualTo(nameof(Trade)));
        }

        [Test]
        public void Validation_failure_exception_contains_error_message()
        {
            SetupValidatorFails("Symbol is required");

            var ex = Assert.ThrowsAsync<ValidationException<Trade>>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));

            Assert.That(ex!.Errors, Has.Some.EqualTo("Symbol is required"));
        }

        [Test]
        public async Task Validation_failure_does_not_acquire_lock()
        {
            SetupValidatorFails("Symbol is required");

            try { await _sut.ExecuteTradeAsync(ValidRequest()); } catch (ValidationException<Trade>) { }

            await _distributedLock.DidNotReceive().AcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>());
        }

        [Test]
        public async Task Cache_hit_returns_cached_result()
        {
            SetupValidatorPasses();
            var expected = new TradeResult { TradeId = "cached-id", ResponseCode = "EXECUTED" };
            _cacheService.GetAsync(Arg.Any<string>()).Returns(JsonSerializer.Serialize(expected));

            var result = await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(result.TradeId, Is.EqualTo("cached-id"));
        }

        [Test]
        public async Task Cache_hit_does_not_acquire_distributed_lock()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>())
                .Returns(JsonSerializer.Serialize(new TradeResult { TradeId = "x", ResponseCode = "EXECUTED" }));

            await _sut.ExecuteTradeAsync(ValidRequest());

            await _distributedLock.DidNotReceive().AcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>());
        }

        [Test]
        public async Task Idempotency_db_hit_with_matching_hash_returns_stored_result()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var request = ValidRequest();
            var storedResult = new TradeResult { TradeId = "existing-id", ResponseCode = "EXECUTED" };

            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CorrelationId = TestCorrelationId,
                RequestHash = ComputeHash(request),
                ResponseBody = JsonSerializer.Serialize(storedResult),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            var result = await _sut.ExecuteTradeAsync(request);

            Assert.That(result.TradeId, Is.EqualTo("existing-id"));
        }

        [Test]
        public async Task Idempotency_db_hit_with_matching_hash_warms_redis_cache()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var request = ValidRequest();
            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CorrelationId = TestCorrelationId,
                RequestHash = ComputeHash(request),
                ResponseBody = JsonSerializer.Serialize(new TradeResult { TradeId = "x", ResponseCode = "EXECUTED" }),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            await _sut.ExecuteTradeAsync(request);

            await _cacheService.Received(1).SetAsync(
                Arg.Is<string>(k => k.Contains(TestCorrelationId.ToString())),
                Arg.Any<string>());
        }

        [Test]
        public void Idempotency_db_hit_with_mismatched_hash_throws_conflict_exception()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CorrelationId = TestCorrelationId,
                RequestHash = "completely-different-hash",
                ResponseBody = "{}",
                CreatedAt = DateTime.UtcNow
            });
            _db.SaveChanges();

            Assert.ThrowsAsync<IdempotencyConflictException>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));
        }

        [Test]
        public void Idempotency_conflict_exception_contains_correlation_id()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                CorrelationId = TestCorrelationId,
                RequestHash = "different-hash",
                ResponseBody = "{}",
                CreatedAt = DateTime.UtcNow
            });
            _db.SaveChanges();

            var ex = Assert.ThrowsAsync<IdempotencyConflictException>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));

            Assert.That(ex!.CorrelationId, Is.EqualTo(TestCorrelationId));
        }

        [Test]
        public async Task New_trade_persists_trade_to_db()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(_db.Trades.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task New_trade_persists_outbox_event_to_db()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(_db.OutboxEvents.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task New_trade_persists_idempotency_record_to_db()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(_db.IdempotencyRecords.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task New_trade_outbox_event_is_unprocessed()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(_db.OutboxEvents.Single().ProcessedAt, Is.Null);
        }

        [Test]
        public async Task New_trade_idempotency_record_stores_request_hash()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var request = ValidRequest();
            await _sut.ExecuteTradeAsync(request);

            Assert.That(_db.IdempotencyRecords.Single().RequestHash, Is.EqualTo(ComputeHash(request)));
        }

        [Test]
        public async Task New_trade_caches_result_in_redis()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(ValidRequest());

            await _cacheService.Received(1).SetAsync(
                Arg.Is<string>(k => k.StartsWith("idempotency:")),
                Arg.Any<string>());
        }

        [Test]
        public async Task New_trade_returns_executed_response_code()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var result = await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(result.ResponseCode, Is.EqualTo("EXECUTED"));
        }

        [Test]
        public async Task New_trade_result_has_trade_id()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var result = await _sut.ExecuteTradeAsync(ValidRequest());

            Assert.That(result.TradeId, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public async Task New_trade_sets_correct_symbol_on_trade()
        {
            SetupValidatorPasses();
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.ExecuteTradeAsync(new ExecuteTradeRequest(100m, 50m)
            {
                Symbol = "GBPUSD",
                Side = TradeSide.Buy, Currency = "GBP", AssetClass = AssetClass.FX
            });

            Assert.That(_db.Trades.Single().Symbol, Is.EqualTo("GBPUSD"));
        }

        [Test]
        public void Unsupported_instrument_throws_ValidationException()
        {
            SetupValidatorPasses();
            _instrumentService.IsValidAsync(Arg.Any<string>(), Arg.Any<AssetClass>())
                .Returns(false);

            Assert.ThrowsAsync<ValidationException<Trade>>(() =>
                _sut.ExecuteTradeAsync(ValidRequest()));
        }

        [Test]
        public async Task Unsupported_instrument_does_not_persist_trade()
        {
            SetupValidatorPasses();
            _instrumentService.IsValidAsync(Arg.Any<string>(), Arg.Any<AssetClass>())
                .Returns(false);

            try { await _sut.ExecuteTradeAsync(ValidRequest()); } catch (ValidationException<Trade>) { }

            Assert.That(_db.Trades.Count(), Is.Zero);
        }
    }
}
