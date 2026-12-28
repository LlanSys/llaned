namespace LE.Domain.Features.ControlPlane.Billing.Enums;

public enum InvoiceLineKind
{
    BaseFee = 1,
    ExtraScripts = 2,
    Usage = 3,
    MinimumCharge = 4,
    Discount = 5,
    Tax = 6,
    Adjustment = 7
}
