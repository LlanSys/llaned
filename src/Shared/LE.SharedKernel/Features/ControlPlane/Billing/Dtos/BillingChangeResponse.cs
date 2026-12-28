namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillingChangeResponse(
    Guid Id,
    Guid? AccountId,
    string Summary,
    string Reason,
    DateTimeOffset ChangedAt,
    string ChangedBy);
