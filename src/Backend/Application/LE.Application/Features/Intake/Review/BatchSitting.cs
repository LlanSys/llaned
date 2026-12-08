namespace LE.Application.Features.Intake.Review;

/// <summary>When and where a batch's scripts were written, or the deadline students uploaded them by.</summary>
public sealed record BatchSitting(Guid BatchId, string Source, DateOnly SittingDate, string? Venue, DateTimeOffset? DueAt);
