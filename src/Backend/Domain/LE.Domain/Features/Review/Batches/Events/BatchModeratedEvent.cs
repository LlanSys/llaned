using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Review.Batches.Events;

/// <summary>A moderator accepted a batch; its marks are final but not released.</summary>
public sealed record BatchModeratedEvent(Guid BatchReviewId, Guid BatchId, Guid ExamId, Guid CourseOfferingId, DateTimeOffset OccurredAt) : IDomainEvent;
