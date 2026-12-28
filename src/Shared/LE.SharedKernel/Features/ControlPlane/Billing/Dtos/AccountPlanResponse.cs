namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record AccountPlanResponse(
    Guid Id,
    Guid PlanId,
    string PlanName,
    int VersionNumber,
    DateOnly StartsOn,
    decimal DiscountPercent,
    DateTimeOffset AssignedAt);
