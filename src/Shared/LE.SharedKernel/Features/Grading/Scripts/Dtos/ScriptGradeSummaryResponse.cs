namespace LE.SharedKernel.Features.Grading.Scripts.Dtos;

/// <summary>One script's grade as listed: student, marks, status and review flags; IsLate when a student uploaded it in the grace period.</summary>
public sealed record ScriptGradeSummaryResponse(
    Guid Id,
    Guid RunId,
    Guid ScriptId,
    Guid StudentId,
    string? RegistrationNumber,
    string? StudentName,
    string Status,
    string? StatusDetail,
    decimal TotalMarks,
    decimal MaxMarks,
    int ReviewCount,
    bool IsCurrent,
    int SchemeVersion,
    int PageCount,
    DateTimeOffset? GradedAt,
    bool IsLate = false);
