using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class AddTaxRateCommandValidator : AbstractValidator<AddTaxRateCommand>
{
    public AddTaxRateCommandValidator()
    {
        RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9._-]+$").WithMessage("Use letters, numbers, dots and dashes.");
        RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Request.Percent).InclusiveBetween(0m, 100m).PrecisionScale(7, 4, true);
        RuleFor(command => command.Request.EffectiveFrom).BillingDay();
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}
