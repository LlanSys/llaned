using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Vendor billing (section Billing). Prices, tax codes and exchange rates are platform data, not settings.</summary>
public sealed class BillingSettings
{
    public const string SectionName = "Billing";
    public const string ManualTax = "Manual";
    public const string NoTax = "None";

    /// <summary>The margin report flags a provider's bill that differs from the ledger by more than this percentage.</summary>
    [Range(0.0, 100.0)]
    public decimal ProviderBillTolerancePercent { get; init; } = 5m;

    /// <summary>None (Development only) or Manual: staff enter the eTIMS or accounting reference before an invoice is issued.</summary>
    [Required]
    public string TaxProvider { get; init; } = ManualTax;

    [Required, StringLength(20, MinimumLength = 1)]
    public string InvoicePrefix { get; init; } = "INV-";

    [Required, StringLength(20, MinimumLength = 1)]
    public string CreditNotePrefix { get; init; } = "CN-";

    /// <summary>Who issues the invoices, as printed on them.</summary>
    public InvoiceSellerSettings Seller { get; init; } = new();
}
