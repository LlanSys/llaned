namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>Call: one provider call. Reversal: takes away a call's cost. Correction: the right cost in its place.</summary>
public enum UsageCostKind
{
    Call = 1,
    Reversal = 2,
    Correction = 3
}
