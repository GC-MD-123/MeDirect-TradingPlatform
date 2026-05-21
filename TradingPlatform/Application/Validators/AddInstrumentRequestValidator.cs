using FluentValidation;
using TradingPlatform.Application.Contracts;

namespace TradingPlatform.Application.Validators
{
    public class AddInstrumentRequestValidator : AbstractValidator<AddInstrumentRequest>
    {
        public AddInstrumentRequestValidator()
        {
            RuleFor(x => x.Symbol)
                .NotEmpty()
                .MaximumLength(20)
                .Matches(@"^[A-Za-z0-9]+$")
                .WithMessage("Symbol must contain only letters and digits.");

            RuleFor(x => x.AssetClass)
                .IsInEnum();

            RuleFor(x => x.Description)
                .MaximumLength(200);
        }
    }
}
