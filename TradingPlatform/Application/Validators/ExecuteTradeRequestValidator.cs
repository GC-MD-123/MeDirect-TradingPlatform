using FluentValidation;
using Microsoft.Extensions.Options;
using TradingPlatform.Application.Contracts;

namespace TradingPlatform.Application.Validators
{
    public class ExecuteTradeRequestValidator : AbstractValidator<ExecuteTradeRequest>
    {
        public ExecuteTradeRequestValidator(IOptionsSnapshot<TradingSettings> settings)
        {
            var supported = settings.Value.SupportedCurrencies;

            RuleFor(x => x.Symbol).NotEmpty();
            RuleFor(x => x.Quantity).GreaterThan(0);
            RuleFor(x => x.Price).GreaterThan(0);
            RuleFor(x => x.Side).IsInEnum();
            RuleFor(x => x.AssetClass).IsInEnum();
            RuleFor(x => x.Currency)
                .NotEmpty()
                .Must(c => supported.Contains(c.ToUpperInvariant()))
                .WithMessage($"Currency must be one of: {string.Join(", ", supported)}.");
        }
    }
}
