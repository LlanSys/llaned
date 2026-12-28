using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class AddExchangeRateCommandValidator : AbstractValidator<AddExchangeRateCommand>
{
    public AddExchangeRateCommandValidator()
    {
        RuleFor(command => command.Request.FromCurrency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.");
        RuleFor(command => command.Request.ToCurrency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.")
            .NotEqual(command => command.Request.FromCurrency).WithMessage("Choose two different currencies.");

        RuleFor(command => command.Request.Rate).GreaterThan(0m).LessThan(1_000_000m).PrecisionScale(14, 8, true);
        RuleFor(command => command.Request.AsOf).BillingDay();
        RuleFor(command => command.Request.Source).NotEmpty().MaximumLength(300);
    }
}
