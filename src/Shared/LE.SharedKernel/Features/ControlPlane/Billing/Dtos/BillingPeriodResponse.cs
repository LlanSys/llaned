namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>CanInvoice: it has ended and has no invoice yet. WaitsForStaff: its last invoice was discarded or credited.</summary>
public sealed record BillingPeriodResponse(
    Guid Id,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string State,
    bool WaitsForStaff,
    bool CanInvoice);
