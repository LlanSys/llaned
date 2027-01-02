namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>What one payment covers of an invoice now.</summary>
public sealed record InvoicePaymentResponse(Guid PaymentId, string Method, string Reference, DateOnly ReceivedOn, decimal Amount);
