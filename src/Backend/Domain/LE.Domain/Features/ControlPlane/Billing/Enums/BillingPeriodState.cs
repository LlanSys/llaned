namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>Open: still counting. Closing: ended, waiting for late records. Closed: invoiced and fixed.</summary>
public enum BillingPeriodState
{
    Open = 1,
    Closing = 2,
    Closed = 3
}
