namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record InvoiceLineResponse(
    string Kind,
    string Description,
    decimal? Quantity,
    decimal? UnitPrice,
    decimal Amount);
