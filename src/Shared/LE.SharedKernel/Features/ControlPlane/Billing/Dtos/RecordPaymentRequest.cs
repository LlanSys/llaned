namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Money received, or tax withheld, in the account's currency. What the invoices do not use becomes the client's credit.</summary>
public sealed record RecordPaymentRequest(
    Guid AccountId,
    string Method,
    string Reference,
    decimal Amount,
    DateOnly ReceivedOn,
    IReadOnlyList<PaymentAllocationRequest> Invoices);
