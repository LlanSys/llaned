using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Vendor billing (section Billing). Prices, tax codes and exchange rates are platform data, not settings.</summary>
public sealed class BillingSettings
{
    public const string SectionName = "Billing";

    /// <summary>The margin report flags a provider's bill that differs from the ledger by more than this percentage.</summary>
    [Range(0.0, 100.0)]
    public decimal ProviderBillTolerancePercent { get; init; } = 5m;
}
