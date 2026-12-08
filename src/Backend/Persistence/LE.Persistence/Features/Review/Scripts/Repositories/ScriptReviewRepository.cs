using LE.Domain.Features.Review.Scripts.Contracts.Repositories;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Scripts.Repositories;

public sealed class ScriptReviewRepository(ReviewDBContext dbContext) : Repository<ScriptReview>(dbContext), IScriptReviewRepository
{
    public async Task<ScriptReview?> LoadAsync(Guid scriptReviewId, CancellationToken cancellationToken)
    {
        return await dbContext.ScriptReviews
            .Include(review => review.Answers)
            .FirstOrDefaultAsync(review => review.Id == scriptReviewId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ScriptReview>> LoadForBatchAsync(Guid batchReviewId, CancellationToken cancellationToken)
    {
        return await dbContext.ScriptReviews
            .Include(review => review.Answers)
            .Where(review => review.BatchReviewId == batchReviewId)
            .OrderBy(review => review.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
