namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The plan version a client is on from a day, with any agreed discount.</summary>
public sealed class AccountPlan
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid BillingAccountId
    {
        get; init;
    }

    public required Guid PricePlanVersionId
    {
        get; init;
    }

    public required DateOnly StartsOn
    {
        get; init;
    }

    public decimal DiscountPercent
    {
        get; init;
    }

    public DateTimeOffset CreatedAt
    {
        get; init;
    }

    public required string CreatedBy
    {
        get; init;
    }

    /// <summary>
    /// The plan that prices a whole period: the one in force on its first day. A client joining part-way through uses its
    /// first plan. A plan that starts later in a period therefore applies from the next period.
    /// </summary>
    public static AccountPlan? For(IEnumerable<AccountPlan> plans, BillingRange period)
    {
        ArgumentNullException.ThrowIfNull(plans);
        var ordered = plans.OrderBy(plan => plan.StartsOn).ThenBy(plan => plan.CreatedAt).ToList();
        return ordered.LastOrDefault(plan => plan.StartsOn <= period.Start)
            ?? ordered.Where(plan => plan.StartsOn <= period.End).GroupBy(plan => plan.StartsOn).FirstOrDefault()?.Last();
    }
}
