namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>An entry in the payments list. A reversal has a negative amount and the reason. Unused is what is still the client's credit.</summary>
public sealed record BillingPaymentResponse(
    Guid Id,
    Guid AccountId,
    string ClientName,
    string Method,
    string Reference,
    decimal Amount,
    string Currency,
    DateOnly ReceivedOn,
    IReadOnlyList<string> Invoices,
    decimal Unused,
    bool IsReversal,
    bool IsReversed,
    string? Reason,
    DateTimeOffset RecordedAt,
    string RecordedBy);
