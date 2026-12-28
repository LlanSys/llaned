namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record UsageCostResponse(
    Guid Id,
    string Workspace,
    string Provider,
    string Model,
    string Unit,
    long InputQuantity,
    long OutputQuantity,
    decimal? Cost,
    string? Currency,
    string State,
    bool IsCorrection,
    bool IsHistorical,
    bool NeedsAttention,
    DateTimeOffset OccurredAt,
    string? RequestId);
