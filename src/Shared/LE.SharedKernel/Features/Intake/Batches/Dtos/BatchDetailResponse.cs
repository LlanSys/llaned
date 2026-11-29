using LE.SharedKernel.Features.Intake.Scripts.Dtos;

namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>A batch with its scripts, computed checks and what the caller may do.</summary>
public sealed record BatchDetailResponse(
    BatchSummaryResponse Summary,
    IReadOnlyList<ScriptSummaryResponse> Scripts,
    BatchChecksResponse Checks,
    IntakePermissionsResponse Can);
