using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

public sealed record InvoiceLine(InvoiceLineKind Kind, decimal Quantity, decimal UnitPrice, decimal Amount);
