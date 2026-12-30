using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>
/// A period with what it would be charged now. Calculation is null when the client has no plan for it. It is complete when no
/// price, tax or exchange rate is missing.
/// </summary>
internal sealed record PricedPeriod(
    BillingAccount Account,
    BillingPeriod Period,
    PricePlan? Plan,
    PricePlanVersion? Version,
    InvoiceCalculation? Calculation,
    int ActiveDays,
    int Scripts,
    bool IsRunning,
    ExchangeRate? Rate,
    bool IsComplete,
    IReadOnlyList<string> Problems)
{
    public InvoiceInput? Input
    {
        get; init;
    }

    public string? TaxName
    {
        get; init;
    }
}
