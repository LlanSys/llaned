using System.Linq.Expressions;
using LE.Domain.Features.Review.Batches.Contracts.Repositories;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Batches.Repositories;

public sealed class BatchReviewRepository(ReviewDBContext dbContext) : Repository<BatchReview>(dbContext), IBatchReviewRepository
{
    public Task<BatchReview?> LoadAsync(Guid batchReviewId, CancellationToken cancellationToken)
    {
        return LoadAsync(review => review.Id == batchReviewId, cancellationToken);
    }

    public Task<BatchReview?> LoadForBatchAsync(Guid batchId, CancellationToken cancellationToken)
    {
        return LoadAsync(review => review.BatchId == batchId, cancellationToken);
    }

    private async Task<BatchReview?> LoadAsync(Expression<Func<BatchReview, bool>> match, CancellationToken cancellationToken)
    {
        return await dbContext.BatchReviews
            .Include(review => review.Sample)
            .Include(review => review.Contributors)
            .AsSplitQuery()
            .FirstOrDefaultAsync(match, cancellationToken)
            .ConfigureAwait(false);
    }
}
