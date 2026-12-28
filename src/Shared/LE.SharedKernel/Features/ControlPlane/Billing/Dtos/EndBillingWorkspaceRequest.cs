namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record EndBillingWorkspaceRequest(DateOnly EndsOn, string Reason);
