namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>A customer workspace that no account pays for now.</summary>
public sealed record BillingWorkspaceOption(Guid TenantId, string Name, string? CustomerReference);
