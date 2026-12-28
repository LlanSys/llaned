using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class CorrectUsageCostCommandValidator : AbstractValidator<CorrectUsageCostCommand>
{
    public CorrectUsageCostCommandValidator()
    {
        RuleFor(command => command.Request.Cost).InclusiveBetween(0m, 1_000_000m).PrecisionScale(15, 8, true);
        RuleFor(command => command.Request.Currency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.");
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}
