namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>An intake batch ready for grading that the caller may grade, and whether a run already exists for it.</summary>
public sealed record GradableBatchResponse(
    Guid BatchId,
    Guid ExamId,
    string ExamTitle,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    int SchemeVersion,
    int ReadyScripts,
    DateTimeOffset? ReadyAt,
    bool HasRun);
