namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Versions are newest first. Markups and target margins are left out for staff who may not see them.</summary>
public sealed record PricePlanResponse(
    Guid Id,
    string Name,
    string Currency,
    string PeriodKind,
    string Model,
    bool IsRetired,
    int Clients,
    IReadOnlyList<PricePlanVersionResponse> Versions);
