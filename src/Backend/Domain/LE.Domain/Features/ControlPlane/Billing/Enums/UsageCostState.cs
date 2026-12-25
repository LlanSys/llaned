namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>
/// Started: saved before the provider call. Settled: the call ended and its quantities are known. Unknown: the call may
/// have been charged but its quantities never arrived, so the entry carries an estimate.
/// </summary>
public enum UsageCostState
{
    Started = 1,
    Settled = 2,
    Unknown = 3
}
