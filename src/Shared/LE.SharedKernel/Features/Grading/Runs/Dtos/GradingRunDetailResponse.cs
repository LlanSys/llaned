using LE.SharedKernel.Features.Grading.Scripts.Dtos;

namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>A run with its current script grades, mark distribution, usage and the actions the caller may take.</summary>
public sealed record GradingRunDetailResponse(
    GradingRunSummaryResponse Run,
    IReadOnlyList<ScriptGradeSummaryResponse> Scripts,
    IReadOnlyList<MarkBucketResponse> Distribution,
    GradingUsageResponse Usage,
    GradingPermissionsResponse Can);
