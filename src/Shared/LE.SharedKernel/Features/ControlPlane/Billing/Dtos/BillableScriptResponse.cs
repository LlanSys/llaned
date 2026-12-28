namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillableScriptResponse(
    Guid Id,
    string Workspace,
    Guid ScriptId,
    DateTimeOffset GradedAt,
    bool IsCharged,
    bool IsHistorical);
