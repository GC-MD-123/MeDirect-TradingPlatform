using Microsoft.EntityFrameworkCore;
using TradingPlatform.Application.Services;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatformTests.Application.Services
{
    [TestFixture]
    public class InstrumentQueryServiceTests
    {
        private TradingDbContext _writeDb = null!;
        private ReadOnlyTradingDbContext _readDb = null!;
        private InstrumentQueryService _sut = null!;
        private const int ActiveInstrumentCount = 2;

        [SetUp]
        public async Task SetUp()
        {
            var dbName = Guid.NewGuid().ToString();

            _writeDb = new TradingDbContext(
                new DbContextOptionsBuilder<TradingDbContext>()
                    .UseInMemoryDatabase(dbName).Options);

            _readDb = new ReadOnlyTradingDbContext(
                new DbContextOptionsBuilder<ReadOnlyTradingDbContext>()
                    .UseInMemoryDatabase(dbName).Options);

            _writeDb.Instruments.AddRange(
                new Instrument { Id = 1, Symbol = "EURUSD", AssetClass = AssetClass.FX, IsActive = true },
                new Instrument { Id = 2, Symbol = "AAPL", AssetClass = AssetClass.Equity, IsActive = true },
                new Instrument { Id = 3, Symbol = "BTCUSD", AssetClass = AssetClass.Crypto, IsActive = false }
            );
            await _writeDb.SaveChangesAsync();

            _sut = new InstrumentQueryService(_readDb);
        }

        [TearDown]
        public void TearDown()
        {
            _writeDb.Dispose();
            _readDb.Dispose();
        }

        [Test]
        public async Task Active_instrument_with_matching_asset_class_returns_true()
        {
            Assert.That(await _sut.IsValidAsync("EURUSD", AssetClass.FX), Is.True);
        }

        [Test]
        public async Task Unknown_symbol_returns_false()
        {
            Assert.That(await _sut.IsValidAsync("INVALID", AssetClass.FX), Is.False);
        }

        [Test]
        public async Task Inactive_instrument_returns_false()
        {
            Assert.That(await _sut.IsValidAsync("BTCUSD", AssetClass.Crypto), Is.False);
        }

        [Test]
        public async Task Symbol_exists_but_wrong_asset_class_returns_false()
        {
            Assert.That(await _sut.IsValidAsync("AAPL", AssetClass.FX), Is.False);
        }

        [Test]
        public async Task Symbol_lookup_is_case_insensitive()
        {
            Assert.That(await _sut.IsValidAsync("eurusd", AssetClass.FX), Is.True);
        }

        [Test]
        public async Task GetAll_returns_only_active_instruments()
        {
            var result = await _sut.GetAllAsync();

            Assert.That(result.Select(i => i.Symbol), Does.Not.Contain("BTCUSD"));
            Assert.That(result, Has.Count.EqualTo(ActiveInstrumentCount));
        }

        [Test]
        public async Task GetAll_orders_by_asset_class_then_symbol()
        {
            var result = await _sut.GetAllAsync();

            Assert.That(result[0].Symbol, Is.EqualTo("EURUSD"));
            Assert.That(result[1].Symbol, Is.EqualTo("AAPL"));
        }
    }
}
