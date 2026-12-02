namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>What the caller may do on the batch.</summary>
public sealed record IntakePermissionsResponse(
    bool Upload,
    bool Resolve,
    bool ManageWindow = false);
