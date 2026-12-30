using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

internal static class PaymentWording
{
    public static string Method(PaymentMethod method)
    {
        return method switch
        {
            PaymentMethod.BankTransfer => "Bank transfer",
            PaymentMethod.MobileMoney => "M-Pesa",
            PaymentMethod.Cheque => "Cheque",
            PaymentMethod.TaxWithheld => "Tax withheld, certificate",
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unsupported payment method.")
        };
    }
}
