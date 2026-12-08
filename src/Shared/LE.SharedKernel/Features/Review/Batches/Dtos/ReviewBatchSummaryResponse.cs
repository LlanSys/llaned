namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>
/// A batch review as listed. Flagged counts scripts with flags still to settle; WaitsForYou means the user may moderate
/// the batch now. Status is Reviewing, InModeration, Returned, Final or Released. The source, sitting date, venue and deadline
/// tell batches of the same exam apart.
/// </summary>
public sealed record ReviewBatchSummaryResponse(
    Guid Id,
    Guid BatchId,
    string ExamTitle,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    string? Source,
    DateOnly? SittingDate,
    string? Venue,
    DateTimeOffset? DueAt,
    string Status,
    int Scripts,
    int Approved,
    int Flagged,
    bool WaitsForYou,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? ReleasedAt);
