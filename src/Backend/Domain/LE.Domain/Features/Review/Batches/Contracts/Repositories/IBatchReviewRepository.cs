using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Batches.Contracts.Repositories;

public interface IBatchReviewRepository : IRepository<BatchReview>
{
    /// <summary>Loads the tracked review with its moderation sample and contributors. The history is not loaded.</summary>
    Task<BatchReview?> LoadAsync(Guid batchReviewId, CancellationToken cancellationToken);

    /// <summary>Loads the tracked review of one intake batch with its moderation sample and contributors.</summary>
    Task<BatchReview?> LoadForBatchAsync(Guid batchId, CancellationToken cancellationToken);
}
