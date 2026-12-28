namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>
/// Everything a period's price depends on. UsageCost is the settled cost in the invoice currency, used by cost-plus plans
/// only; null means it is not known yet. TaxPercent is null when no tax rate applies yet.
/// </summary>
public sealed record InvoiceInput(
    InvoiceTerms Terms,
    int PeriodDays,
    int ActiveDays,
    int Scripts,
    decimal DiscountPercent,
    decimal? UsageCost,
    decimal? TaxPercent);
