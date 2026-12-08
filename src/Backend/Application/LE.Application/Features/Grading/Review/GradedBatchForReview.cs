namespace LE.Application.Features.Grading.Review;

/// <summary>A batch with a finished grading run.</summary>
public sealed record GradedBatchForReview(Guid BatchId, Guid CourseOfferingId);
