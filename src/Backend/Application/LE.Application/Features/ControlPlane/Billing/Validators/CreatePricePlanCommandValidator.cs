using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class CreatePricePlanCommandValidator : AbstractValidator<CreatePricePlanCommand>
{
    public CreatePricePlanCommandValidator()
    {
        RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Request.Currency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.");
        RuleFor(command => command.Request.PeriodKind).Must(value => BillingChoices.PeriodKinds.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a month, term or year.");
        RuleFor(command => command.Request.Model).Must(value => BillingChoices.PricingModels.Contains(value, StringComparer.Ordinal)).WithMessage("Choose how the plan charges.");
        RuleFor(command => command.Request.Amounts).NotNull().SetValidator(new PricePlanAmountsValidator());
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}
