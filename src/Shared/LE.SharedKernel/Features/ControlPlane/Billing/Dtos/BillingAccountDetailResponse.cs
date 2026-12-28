namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillingAccountDetailResponse(BillingAccountResponse Account, IReadOnlyList<BillingWorkspaceResponse> Workspaces, IReadOnlyList<AccountPlanResponse> Plans);
