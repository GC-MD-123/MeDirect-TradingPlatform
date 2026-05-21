using FluentValidation.Results;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Validators;
using TradingPlatform.Domain;

namespace TradingPlatformTests.Application.Validators
{
    public class ExecuteTradeRequestValidatorTests
    {
        private static readonly ExecuteTradeRequestValidator _validator = CreateValidator();

        private static ExecuteTradeRequestValidator CreateValidator()
        {
            var snapshot = Substitute.For<IOptionsSnapshot<TradingSettings>>();
            snapshot.Value.Returns(new TradingSettings
            {
                SupportedCurrencies = ["USD", "EUR", "GBP", "JPY"]
            });
            return new ExecuteTradeRequestValidator(snapshot);
        }

        private static ExecuteTradeRequest ValidRequest() =>
            new(100m, 50.25m)
            {
                Symbol     = "EURUSD",
                Side       = TradeSide.Buy,
                Currency   = "USD",
                AssetClass = AssetClass.FX
            };

        [Test]
        public void Valid_request_passes_validation()
        {
            var result = _validator.Validate(ValidRequest());
            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void Empty_symbol_fails_validation()
        {
            var request = ValidRequest() with { Symbol = "" };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(ExecuteTradeRequest.Symbol)));
        }

        [Test]
        public void Zero_quantity_fails_validation()
        {
            var request = new ExecuteTradeRequest(0m, 50.25m)
            {
                Symbol = "EURUSD",
                Side = TradeSide.Buy, Currency = "USD", AssetClass = AssetClass.FX
            };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(ExecuteTradeRequest.Quantity)));
        }

        [Test]
        public void Negative_price_fails_validation()
        {
            var request = new ExecuteTradeRequest(100m, -1m)
            {
                Symbol = "EURUSD",
                Side = TradeSide.Buy, Currency = "USD", AssetClass = AssetClass.FX
            };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(ExecuteTradeRequest.Price)));
        }

        [Test]
        public void Empty_currency_fails_validation()
        {
            var request = ValidRequest() with { Currency = "" };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(ExecuteTradeRequest.Currency)));
        }

        [Test]
        public void Unsupported_currency_fails_validation()
        {
            var request = ValidRequest() with { Currency = "XYZ" };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(
                e => e.PropertyName == nameof(ExecuteTradeRequest.Currency)));
        }

        [Test]
        public void Multiple_invalid_fields_reports_all_errors()
        {
            var request = new ExecuteTradeRequest(0m, 0m)
            {
                Symbol = "",
                Side = TradeSide.Buy, Currency = "USD", AssetClass = AssetClass.FX
            };
            var result = _validator.Validate(request);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Count, Is.GreaterThanOrEqualTo(3));
        }
    }
}
