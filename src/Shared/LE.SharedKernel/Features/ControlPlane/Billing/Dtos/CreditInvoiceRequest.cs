namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record CreditInvoiceRequest(string Reason, string? TaxReference);
