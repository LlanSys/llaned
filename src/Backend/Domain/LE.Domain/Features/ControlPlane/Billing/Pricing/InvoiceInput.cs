namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>
/// Everything a period's price depends on. UsageCost is the settled cost in the invoice currency, used by cost-plus plans
/// only; null means it is not known yet. TaxPercent is null when no tax rate applies yet. Adjustments
/// put right what earlier periods were charged; they are taxed, but no minimum or discount applies to them.
/// </summary>
public sealed record InvoiceInput(
    InvoiceTerms Terms,
    int PeriodDays,
    int ActiveDays,
    int Scripts,
    decimal DiscountPercent,
    decimal? UsageCost,
    decimal? TaxPercent,
    IReadOnlyList<decimal>? Adjustments = null);
