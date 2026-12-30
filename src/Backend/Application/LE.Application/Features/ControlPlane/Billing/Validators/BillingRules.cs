using FluentValidation;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

internal static class BillingRules
{
    private static readonly DateOnly Earliest = new(2020, 1, 1);
    private static readonly DateOnly Latest = new(2100, 12, 31);

    /// <summary>Every billing change stores why it was made.</summary>
    public static IRuleBuilderOptions<T, string> BillingReason<T>(this IRuleBuilder<T, string> rule)
    {
        return rule.NotEmpty().WithMessage("Enter a reason.").MaximumLength(500);
    }

    public static IRuleBuilderOptions<T, decimal> BillingAmount<T>(this IRuleBuilder<T, decimal> rule)
    {
        return rule.GreaterThan(0).PrecisionScale(14, 2, true).WithMessage("Enter an amount above zero, with at most two decimals.");
    }

    public static IRuleBuilderOptions<T, DateOnly> BillingDay<T>(this IRuleBuilder<T, DateOnly> rule)
    {
        return rule.InclusiveBetween(Earliest, Latest).WithMessage("Enter a date between 2020 and 2100.");
    }
}
