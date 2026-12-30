namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record OpenInvoiceResponse(Guid Id, string Number, DateOnly DueOn, decimal Total, decimal LeftToPay, bool IsOverdue);
