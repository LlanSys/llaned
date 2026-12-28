namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>How often a client is charged. Month: a calendar month. Term: dates that staff enter. Year: twelve months.</summary>
public enum BillingPeriodKind
{
    Month = 1,
    Term = 2,
    Year = 3
}
