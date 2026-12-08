using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Review.Batches.Events;

/// <summary>Students can now see the marks of a batch.</summary>
public sealed record MarksReleasedEvent(Guid BatchReviewId, Guid BatchId, Guid ExamId, Guid CourseOfferingId, DateTimeOffset OccurredAt) : IDomainEvent;
