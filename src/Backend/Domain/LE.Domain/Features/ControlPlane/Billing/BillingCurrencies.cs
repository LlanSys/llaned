namespace LE.Domain.Features.ControlPlane.Billing;

/// <summary>The currencies a client can be priced in, and how amounts in them are rounded.</summary>
public static class BillingCurrencies
{
    public const string Kes = "KES";
    public const string Usd = "USD";

    public static IReadOnlyList<string> All { get; } = [Kes, Usd];

    public static bool IsSupported(string? currency)
    {
        return currency is not null && All.Contains(currency, StringComparer.Ordinal);
    }

    /// <summary>Rounds to the smallest unit (one cent in both currencies), half away from zero.</summary>
    public static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
