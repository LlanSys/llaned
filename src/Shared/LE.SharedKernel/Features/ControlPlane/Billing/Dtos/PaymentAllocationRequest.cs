namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>The part of a payment that covers one invoice.</summary>
public sealed record PaymentAllocationRequest(Guid InvoiceId, decimal Amount);
