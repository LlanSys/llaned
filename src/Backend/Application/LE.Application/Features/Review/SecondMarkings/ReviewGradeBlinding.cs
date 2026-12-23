using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.Review.Contracts;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>
/// Hides grading from an exam's second marker until moderation. A batch without a review yet follows the exam's latest
/// choice, which its review will copy.
/// </summary>
internal sealed class ReviewGradeBlinding(IReviewUnitOfWork unit) : IGradeBlinding
{
    public async Task<IReadOnlySet<Guid>> HiddenBatchesAsync(string userId, IReadOnlyCollection<GradedBatchKey> batches, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batches);

        if (batches.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var examIds = batches.Select(batch => batch.ExamId).Distinct().ToList();
        var reviews = await unit.Batches.ListAsync(query => query.Where(review => examIds.Contains(review.ExamId)), cancellationToken).ConfigureAwait(false);
        var byBatch = reviews.ToDictionary(review => review.BatchId);
        var planned = reviews.Where(review => review.SecondMarkingPlannedAt is not null).GroupBy(review => review.ExamId)
            .ToDictionary(group => group.Key, group => group.MaxBy(review => review.SecondMarkingPlannedAt)!);

        return batches.Where(batch => byBatch.TryGetValue(batch.BatchId, out var review)
            ? review.HidesMarksFrom(userId)
            : planned.TryGetValue(batch.ExamId, out var plan) && plan.IsSecondMarker(userId)).Select(batch => batch.BatchId).ToHashSet();
    }
}
