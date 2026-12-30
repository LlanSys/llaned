namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>Why staff must look at a draft before it is sent, even for a client with automatic sending.</summary>
public static class InvoiceHold
{
    /// <summary>A total that moves by more than this share of the last one is checked by a person.</summary>
    private const decimal UsualChange = 0.5m;

    public static IReadOnlyList<string> Reasons(InvoiceCalculation? calculation, decimal? lastTotal, bool hasUnresolvedUsage, IEnumerable<string> problems)
    {
        var reasons = problems.ToList();
        var total = calculation?.Total ?? 0m;

        if (hasUnresolvedUsage)
        {
            reasons.Add("Some paid calls in this period have no confirmed cost yet.");
        }

        if (lastTotal is not { } last)
        {
            reasons.Add("This is the client's first invoice.");
        }
        else if (Math.Abs(total - last) > Math.Abs(last) * UsualChange)
        {
            reasons.Add("The total differs from the last invoice by more than 50%.");
        }

        if (total <= 0)
        {
            reasons.Add(total < 0 ? "The total is below zero." : "The total is zero.");
        }

        return [.. reasons.Distinct(StringComparer.Ordinal)];
    }
}
