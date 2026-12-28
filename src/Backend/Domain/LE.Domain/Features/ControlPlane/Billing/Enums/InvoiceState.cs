namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>Only an issued or credited invoice has a number. Discarded and credited ones charge nothing.</summary>
public enum InvoiceState
{
    Draft = 1,
    Approved = 2,
    Discarded = 3,
    Issued = 4,
    Credited = 5
}
