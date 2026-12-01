namespace LE.Domain.Features.Grading.Runs.Enums;

/// <summary>
/// Queued, Running, then Completed or CompletedWithReview. Paused when the cost guard stops it; Failed when every
/// script failed; Cancelled by a person.
/// </summary>
public enum GradingRunStatus
{
    Queued = 1,
    Running = 2,
    Completed = 3,
    CompletedWithReview = 4,
    Failed = 5,
    Cancelled = 6,
    Paused = 7
}
