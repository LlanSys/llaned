using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

public sealed record InvoiceCalculation(IReadOnlyList<InvoiceLine> Lines)
{
    public decimal Net => Lines.Where(line => line.Kind != InvoiceLineKind.Tax).Sum(line => line.Amount);

    public decimal Tax => Lines.Where(line => line.Kind == InvoiceLineKind.Tax).Sum(line => line.Amount);

    public decimal Total => Lines.Sum(line => line.Amount);
}
