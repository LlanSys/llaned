namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record LinkBillingWorkspaceRequest(Guid TenantId, DateOnly StartsOn, string Reason);
