namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>
/// An invoice has a number from Issued on. Discarded and credited ones charge nothing. An invoice whose balance was credited
/// after part of it was paid is Paid, because the part that was paid is still a charge.
/// </summary>
public enum InvoiceState
{
    Draft = 1,
    Approved = 2,
    Discarded = 3,
    Issued = 4,
    Credited = 5,
    PartlyPaid = 6,
    Paid = 7
}
