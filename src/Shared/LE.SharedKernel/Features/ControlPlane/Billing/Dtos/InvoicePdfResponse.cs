namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record InvoicePdfResponse(string FileName, byte[] Content);
