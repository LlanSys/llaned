using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>A period with what it would be charged now. Calculation is null when the client has no plan for it.</summary>
internal sealed record PricedPeriod(
    BillingAccount Account,
    BillingPeriod Period,
    PricePlan? Plan,
    PricePlanVersion? Version,
    InvoiceCalculation? Calculation,
    int ActiveDays,
    int Scripts,
    bool IsRunning,
    IReadOnlyList<string> Problems);
