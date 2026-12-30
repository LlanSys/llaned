namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>How a client settled. Withheld tax was paid to the tax authority instead of us; its certificate is the proof.</summary>
public enum PaymentMethod
{
    BankTransfer = 1,
    MobileMoney = 2,
    Cheque = 3,
    TaxWithheld = 4
}
