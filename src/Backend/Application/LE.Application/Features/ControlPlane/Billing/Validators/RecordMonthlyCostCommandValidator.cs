using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class RecordMonthlyCostCommandValidator : AbstractValidator<RecordMonthlyCostCommand>
{
    public RecordMonthlyCostCommandValidator()
    {
        RuleFor(command => command.Request.Month).BillingDay();
        RuleFor(command => command.Request.Kind).Must(value => BillingChoices.MonthlyCostKinds.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a shared cost or a provider bill.");
        RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Request.Amount).InclusiveBetween(0m, 1_000_000_000m).PrecisionScale(14, 4, true);
        RuleFor(command => command.Request.Currency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.");
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}
