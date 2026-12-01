namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>A grading run as listed: its batch, exam, offering, provider, status and tally.</summary>
public sealed record GradingRunSummaryResponse(
    Guid Id,
    Guid BatchId,
    Guid ExamId,
    string ExamTitle,
    Guid CourseOfferingId,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    int SchemeVersion,
    string Trigger,
    string Provider,
    string Model,
    string Status,
    string? StatusDetail,
    int TotalScripts,
    int GradedScripts,
    int ReviewScripts,
    int FailedScripts,
    decimal EstimatedCostUsd,
    DateTimeOffset QueuedAt,
    DateTimeOffset? CompletedAt);
