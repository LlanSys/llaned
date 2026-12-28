using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class AddProviderPriceCommandValidator : AbstractValidator<AddProviderPriceCommand>
{
    public AddProviderPriceCommandValidator()
    {
        RuleFor(command => command.Request.Provider).NotEmpty().MaximumLength(64).Matches("^[A-Za-z0-9._-]+$").WithMessage("Use the provider's key, without spaces.");
        RuleFor(command => command.Request.Model).NotEmpty().MaximumLength(128).Matches("^[A-Za-z0-9._:-]+$").WithMessage("Use the provider's model name, without spaces.");
        RuleFor(command => command.Request.Unit).Must(value => BillingChoices.PaidUnits.Contains(value, StringComparer.Ordinal)).WithMessage("Choose tokens or pages.");
        RuleFor(command => command.Request.InputPrice).InclusiveBetween(0m, 100_000m).PrecisionScale(14, 8, true);
        RuleFor(command => command.Request.OutputPrice).InclusiveBetween(0m, 100_000m).PrecisionScale(14, 8, true);
        RuleFor(command => command.Request).Must(request => request.InputPrice > 0 || request.OutputPrice > 0).WithName("Price").WithMessage("Enter a price above zero.");
        RuleFor(command => command.Request.PerQuantity).InclusiveBetween(1, 1_000_000_000);
        RuleFor(command => command.Request.EffectiveFrom).BillingDay();
        RuleFor(command => command.Request.Source).NotEmpty().MaximumLength(300);
    }
}
