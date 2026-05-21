using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Exceptions;
using TradingPlatform.Application.Services;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatformTests.Application.Services
{
    [TestFixture]
    public class InstrumentCommandServiceTests
    {
        private TradingDbContext _db = null!;
        private IValidator<AddInstrumentRequest> _validator = null!;
        private InstrumentCommandService _sut = null!;
        private const int InitialNumberOfInstruments = 2;

        [SetUp]
        public async Task SetUp()
        {
            _db = new TradingDbContext(
                new DbContextOptionsBuilder<TradingDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

            _db.Instruments.AddRange(
                new Instrument { Id = 1, Symbol = "EURUSD", AssetClass = AssetClass.FX,    IsActive = true },
                new Instrument { Id = 2, Symbol = "BTCUSD", AssetClass = AssetClass.Crypto, IsActive = false }
            );
            await _db.SaveChangesAsync();

            _validator = Substitute.For<IValidator<AddInstrumentRequest>>();
            _validator.Validate(Arg.Any<AddInstrumentRequest>()).Returns(new ValidationResult());

            _sut = new InstrumentCommandService(_db, _validator);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        private static AddInstrumentRequest ValidRequest() => new()
        {
            Symbol = "MSFT", AssetClass = AssetClass.Equity, Description = "Microsoft Corp."
        };

        private void SetupValidatorFails(string error) =>
            _validator.Validate(Arg.Any<AddInstrumentRequest>())
                .Returns(new ValidationResult([new ValidationFailure("Symbol", error)]));

        [Test]
        public void Add_with_invalid_request_throws_ValidationException()
        {
            SetupValidatorFails("Symbol is required");

            Assert.ThrowsAsync<ValidationException<Instrument>>(() =>
                _sut.AddAsync(ValidRequest()));
        }

        [Test]
        public void Validation_exception_carries_entity_name()
        {
            SetupValidatorFails("Symbol is required");

            var ex = Assert.ThrowsAsync<ValidationException<Instrument>>(() =>
                _sut.AddAsync(ValidRequest()));

            Assert.That(ex!.Entity, Is.EqualTo(nameof(Instrument)));
        }

        [Test]
        public async Task Validation_failure_does_not_persist_instrument()
        {
            SetupValidatorFails("Symbol is required");

            try { await _sut.AddAsync(ValidRequest()); } catch (ValidationException<Instrument>) { }

            Assert.That(_db.Instruments.Count(), Is.EqualTo(InitialNumberOfInstruments));
        }

        [Test]
        public async Task Add_persists_instrument_to_db()
        {
            await _sut.AddAsync(ValidRequest());

            Assert.That(await _db.Instruments.AnyAsync(i => i.Symbol == "MSFT"), Is.True);
        }

        [Test]
        public async Task Add_returns_instrument_with_db_assigned_id()
        {
            var instrument = await _sut.AddAsync(ValidRequest());

            Assert.That(instrument.Id, Is.GreaterThan(0));
        }

        [Test]
        public async Task Add_uppercases_symbol()
        {
            var instrument = await _sut.AddAsync(ValidRequest() with { Symbol = "msft" });

            Assert.That(instrument.Symbol, Is.EqualTo("MSFT"));
        }

        [Test]
        public async Task Deactivate_returns_true_for_active_instrument()
        {
            Assert.That(await _sut.DeactivateAsync(1), Is.True);
        }

        [Test]
        public async Task Deactivate_sets_instrument_inactive()
        {
            await _sut.DeactivateAsync(1);

            var instrument = await _db.Instruments.FindAsync(1);
            Assert.That(instrument!.IsActive, Is.False);
        }

        [Test]
        public async Task Deactivate_returns_false_for_unknown_id()
        {
            Assert.That(await _sut.DeactivateAsync(999), Is.False);
        }

        [Test]
        public async Task Deactivate_returns_false_for_already_inactive_instrument()
        {
            Assert.That(await _sut.DeactivateAsync(2), Is.False);
        }
    }
}
