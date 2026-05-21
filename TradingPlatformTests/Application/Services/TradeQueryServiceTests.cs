using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Text.Json;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Application.Services;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Correlation;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatformTests.Application.Services
{
    [TestFixture]
    public class TradeQueryServiceTests
    {
        private TradingDbContext _writeDb = null!;
        private ReadOnlyTradingDbContext _readDb = null!;
        private ICacheService _cacheService = null!;
        private ICorrelationIdContext _correlationIdContext = null!;
        private ICurrentUserContext _currentUserContext = null!;
        private TradeQueryService _sut = null!;

        private const string DefaultClientId = "256b78f5-402c-4bdd-8e85-0b26f9107adb";
        private const string ClientIdA = "8cc29094-d56a-4ca0-a77c-25e1ce347d29";
        private const string ClientIdB = "c10d9136-52dc-413f-a5de-62a2e4c1c4b2";

        [SetUp]
        public void SetUp()
        {
            // Register both contexts against the same named in-memory database so the
            // read context sees what the write context inserts (shared application service provider).
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddDbContext<TradingDbContext>(opt => opt.UseInMemoryDatabase(dbName));
            services.AddDbContext<ReadOnlyTradingDbContext>(opt =>
                opt.UseInMemoryDatabase(dbName)
                   .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

            var sp = services.BuildServiceProvider();
            _writeDb = sp.GetRequiredService<TradingDbContext>();
            _readDb = sp.GetRequiredService<ReadOnlyTradingDbContext>();

            _cacheService = Substitute.For<ICacheService>();
            _correlationIdContext = Substitute.For<ICorrelationIdContext>();
            _correlationIdContext.CorrelationId.Returns(Guid.NewGuid());
            _currentUserContext = Substitute.For<ICurrentUserContext>();
            _currentUserContext.IsAdmin.Returns(true);

            _sut = new TradeQueryService(
                _readDb,
                Substitute.For<ILogger<TradeQueryService>>(),
                _cacheService,
                _correlationIdContext,
                _currentUserContext);
        }

        [TearDown]
        public void TearDown()
        {
            _readDb.Dispose();
            _writeDb.Dispose();
        }

        private Trade BuildTrade(Guid? id = null) => new()
        {
            Id             = id ?? Guid.NewGuid(),
            CorrelationId  = Guid.NewGuid(),
            Symbol         = "EURUSD",
            AssetClass     = AssetClass.FX,
            Side           = TradeSide.Buy,
            Quantity       = 100m,
            Price          = 1.10m,
            Currency       = "USD",
            Notional       = 100m * 1.10m,
            ClientId       = DefaultClientId,
            ExecutedAt     = DateTime.UtcNow,
            SettlementDate = DateTime.UtcNow.Date.AddDays(2),
            Status         = TradeStatus.Executed,
        };

        [Test]
        public async Task GetById_cache_hit_returns_cached_result()
        {
            var expected = new TradeResult { TradeId = "cached-id", ResponseCode = "EXECUTED" };
            _cacheService.GetAsync(Arg.Any<string>()).Returns(JsonSerializer.Serialize(expected));

            var result = await _sut.GetByIdAsync(Guid.NewGuid());

            Assert.That(result!.TradeId, Is.EqualTo("cached-id"));
        }

        [Test]
        public async Task GetById_cache_hit_does_not_query_db()
        {
            _cacheService.GetAsync(Arg.Any<string>())
                .Returns(JsonSerializer.Serialize(new TradeResult { TradeId = "x", ResponseCode = "EXECUTED" }));

            await _sut.GetByIdAsync(Guid.NewGuid());

            Assert.That(_readDb.Trades.Count(), Is.Zero);
        }

        [Test]
        public async Task GetById_cache_miss_returns_trade_from_db()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var trade = BuildTrade();
            _writeDb.Trades.Add(trade);
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetByIdAsync(trade.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.TradeId, Is.EqualTo(trade.Id.ToString()));
        }

        [Test]
        public async Task GetById_cache_miss_caches_result_in_redis()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var trade = BuildTrade();
            _writeDb.Trades.Add(trade);
            await _writeDb.SaveChangesAsync();

            await _sut.GetByIdAsync(trade.Id);

            await _cacheService.Received(1).SetAsync(
                trade.Id.ToString(),
                Arg.Any<string>());
        }

        [Test]
        public async Task GetById_trade_not_found_returns_null()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            var result = await _sut.GetByIdAsync(Guid.NewGuid());

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetById_trade_not_found_does_not_cache()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);

            await _sut.GetByIdAsync(Guid.NewGuid());

            await _cacheService.DidNotReceive().SetAsync(Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        public async Task GetAll_returns_all_trades()
        {
            _writeDb.Trades.AddRange(BuildTrade(), BuildTrade(), BuildTrade());
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 });

            Assert.That(result.Items.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task GetAll_returns_correct_total_count()
        {
            _writeDb.Trades.AddRange(BuildTrade(), BuildTrade(), BuildTrade());
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 2 });

            Assert.That(result.TotalCount, Is.EqualTo(3));
        }

        [Test]
        public async Task GetAll_respects_page_size()
        {
            _writeDb.Trades.AddRange(BuildTrade(), BuildTrade(), BuildTrade());
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 2 });

            Assert.That(result.Items.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task GetAll_empty_db_returns_empty_items()
        {
            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 });

            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.EqualTo(0));
        }

        [Test]
        public async Task GetById_client_can_see_own_trade()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);
            _currentUserContext.IsAdmin.Returns(false);
            _currentUserContext.ClientId.Returns(ClientIdA);

            var trade = BuildTrade();
            trade.ClientId = ClientIdA;
            _writeDb.Trades.Add(trade);
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetByIdAsync(trade.Id);

            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public async Task GetById_client_cannot_see_another_clients_trade()
        {
            _cacheService.GetAsync(Arg.Any<string>()).Returns((string?)null);
            _currentUserContext.IsAdmin.Returns(false);
            _currentUserContext.ClientId.Returns(ClientIdA);

            var trade = BuildTrade();
            trade.ClientId = ClientIdB;
            _writeDb.Trades.Add(trade);
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetByIdAsync(trade.Id);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetById_client_cannot_see_cached_trade_owned_by_another_client()
        {
            _currentUserContext.IsAdmin.Returns(false);
            _currentUserContext.ClientId.Returns(ClientIdA);
            var cachedTrade = new TradeResult { TradeId = "some-id", ClientId = ClientIdB, ResponseCode = "EXECUTED" };
            _cacheService.GetAsync(Arg.Any<string>()).Returns(JsonSerializer.Serialize(cachedTrade));

            var result = await _sut.GetByIdAsync(Guid.NewGuid());

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAll_client_sees_only_own_trades()
        {
            _currentUserContext.IsAdmin.Returns(false);
            _currentUserContext.ClientId.Returns(ClientIdA);

            var aliceTrade1 = BuildTrade(); aliceTrade1.ClientId = ClientIdA;
            var aliceTrade2 = BuildTrade(); aliceTrade2.ClientId = ClientIdA;
            var bobTrade    = BuildTrade(); bobTrade.ClientId    = ClientIdB;
            _writeDb.Trades.AddRange(aliceTrade1, aliceTrade2, bobTrade);
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 });

            Assert.That(result.Items.Count,  Is.EqualTo(2));
            Assert.That(result.TotalCount,   Is.EqualTo(2));
            Assert.That(result.Items, Has.All.Matches<TradeResult>(t => t.ClientId == ClientIdA));
        }

        [Test]
        public async Task GetAll_admin_sees_all_trades()
        {
            _currentUserContext.IsAdmin.Returns(true);

            var aliceTrade = BuildTrade();
            aliceTrade.ClientId = ClientIdA;
            var bobTrade = BuildTrade();
            bobTrade.ClientId = ClientIdB;
            _writeDb.Trades.AddRange(aliceTrade, bobTrade);
            await _writeDb.SaveChangesAsync();

            var result = await _sut.GetAllAsync(new PaginationParams { PageNumber = 1, PageSize = 10 });

            Assert.That(result.TotalCount, Is.EqualTo(2));
        }
    }
}
