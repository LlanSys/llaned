using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Grading.Runs.Events;

/// <summary>Every script in a run has a grade (or failed); NeedsReview counts the scripts a person should check.</summary>
public sealed record GradingRunCompletedEvent(
    Guid RunId,
    Guid BatchId,
    Guid ExamId,
    int SchemeVersion,
    int Graded,
    int NeedsReview,
    int Failed,
    DateTimeOffset OccurredAt) : IDomainEvent;
