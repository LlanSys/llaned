using LE.SharedKernel.Features.Grading.Runs.Dtos;

namespace LE.SharedKernel.Features.Grading.Scripts.Dtos;

/// <summary>A script grade with per-answer results, criterion scores and reasons, and the audit of how it was produced.</summary>
public sealed record ScriptGradeDetailResponse(
    ScriptGradeSummaryResponse Grade,
    IReadOnlyList<AnswerGradeResponse> Answers,
    GradingAuditResponse Audit,
    GradingPermissionsResponse Can);
