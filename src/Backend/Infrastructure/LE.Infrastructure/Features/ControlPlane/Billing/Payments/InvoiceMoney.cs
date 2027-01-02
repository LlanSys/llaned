using LE.Domain.Features.ControlPlane.Billing.Entities;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

/// <summary>What was paid and credited of an invoice so far.</summary>
internal readonly record struct InvoiceMoney(decimal Paid, decimal Credited)
{
    /// <summary>What the client still owes on it. A credited, discarded or unissued invoice is owed nothing.</summary>
    public decimal Left(Invoice invoice)
    {
        return invoice.IsCharged ? invoice.Total - Paid - Credited : 0m;
    }
}
