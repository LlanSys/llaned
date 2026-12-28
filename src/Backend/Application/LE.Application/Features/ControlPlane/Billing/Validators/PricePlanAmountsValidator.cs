using FluentValidation;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class PricePlanAmountsValidator : AbstractValidator<PricePlanAmounts>
{
    public PricePlanAmountsValidator()
    {
        RuleFor(amounts => amounts.BaseFee).InclusiveBetween(0m, 1_000_000_000m).PrecisionScale(12, 2, true);
        RuleFor(amounts => amounts.IncludedScripts).InclusiveBetween(0, 100_000_000);
        RuleFor(amounts => amounts.ExtraScriptPrice).InclusiveBetween(0m, 1_000_000m).PrecisionScale(11, 4, true);
        RuleFor(amounts => amounts.MinimumCharge).InclusiveBetween(0m, 1_000_000_000m).PrecisionScale(12, 2, true);
        RuleFor(amounts => amounts.MarkupPercent).InclusiveBetween(0m, 10_000m).PrecisionScale(9, 4, true);
        RuleFor(amounts => amounts.TargetMarginPercent).InclusiveBetween(0m, 100m).PrecisionScale(7, 4, true);
        RuleFor(amounts => amounts.TaxCode).MaximumLength(20);
    }
}
