namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillingWorkspaceResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string? CustomerReference,
    DateOnly StartsOn,
    DateOnly? EndsOn);
