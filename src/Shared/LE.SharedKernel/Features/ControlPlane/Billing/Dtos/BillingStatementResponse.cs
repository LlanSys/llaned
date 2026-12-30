namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>A statement that was emailed to the client.</summary>
public sealed record BillingStatementResponse(Guid Id, DateOnly StartsOn, DateOnly EndsOn, DateTimeOffset SentAt, string? EmailState);
