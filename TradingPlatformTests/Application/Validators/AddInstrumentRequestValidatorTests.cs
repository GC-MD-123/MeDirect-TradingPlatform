using FluentValidation.Results;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Validators;
using TradingPlatform.Domain;

namespace TradingPlatformTests.Application.Validators
{
    [TestFixture]
    public class AddInstrumentRequestValidatorTests
    {
        private static readonly AddInstrumentRequestValidator _validator = new();

        private static AddInstrumentRequest ValidRequest() => new()
        {
            Symbol      = "EURUSD",
            AssetClass  = AssetClass.FX,
            Description = "Euro / US Dollar"
        };

        [Test]
        public void Valid_request_passes_validation()
        {
            var result = _validator.Validate(ValidRequest());

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void Empty_description_passes_validation()
        {
            var result = _validator.Validate(ValidRequest() with { Description = "" });

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void Empty_symbol_fails_validation()
        {
            var result = _validator.Validate(ValidRequest() with { Symbol = "" });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(AddInstrumentRequest.Symbol)));
        }

        [Test]
        public void Symbol_exceeding_20_characters_fails_validation()
        {
            var result = _validator.Validate(ValidRequest() with { Symbol = new string('A', 21) });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(AddInstrumentRequest.Symbol)));
        }

        [TestCase("EUR-USD")]
        [TestCase("EUR USD")]
        [TestCase("EUR/USD")]
        [TestCase("EUR.USD")]
        public void Symbol_with_special_characters_fails_validation(string symbol)
        {
            var result = _validator.Validate(ValidRequest() with { Symbol = symbol });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(AddInstrumentRequest.Symbol)));
        }

        [TestCase("eurusd")]
        [TestCase("EURUSD")]
        [TestCase("Eurusd")]
        public void Symbol_accepts_mixed_case(string symbol)
        {
            var result = _validator.Validate(ValidRequest() with { Symbol = symbol });

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void Invalid_asset_class_fails_validation()
        {
            var result = _validator.Validate(ValidRequest() with { AssetClass = (AssetClass)99 });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(AddInstrumentRequest.AssetClass)));
        }

        [Test]
        public void Description_exceeding_200_characters_fails_validation()
        {
            var result = _validator.Validate(ValidRequest() with { Description = new string('x', 201) });

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(AddInstrumentRequest.Description)));
        }

        [Test]
        public void Multiple_invalid_fields_reports_all_errors()
        {
            var request = new AddInstrumentRequest
            {
                Symbol      = "",
                AssetClass  = (AssetClass)99,
                Description = new string('x', 201)
            };

            var result = _validator.Validate(request);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Count, Is.GreaterThanOrEqualTo(3));
        }
    }
}
