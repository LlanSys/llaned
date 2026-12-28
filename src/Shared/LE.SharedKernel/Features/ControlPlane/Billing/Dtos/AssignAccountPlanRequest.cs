namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Gives the account the newest version of a plan.</summary>
public sealed record AssignAccountPlanRequest(
    Guid PlanId,
    DateOnly StartsOn,
    decimal DiscountPercent,
    string Reason);
