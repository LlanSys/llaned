using LE.Domain.Features.Review.SecondMarkings.Contracts.Repositories;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.SecondMarkings.Repositories;

public sealed class SecondMarkingRepository(ReviewDBContext dbContext) : Repository<SecondMarking>(dbContext), ISecondMarkingRepository
{
    public async Task<SecondMarking?> LoadForScriptAsync(Guid scriptReviewId, CancellationToken cancellationToken)
    {
        return await dbContext.SecondMarkings
            .Include(marking => marking.Marks)
            .FirstOrDefaultAsync(marking => marking.ScriptReviewId == scriptReviewId && !marking.IsSuperseded, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<SecondMarking>> LoadForBatchAsync(Guid batchReviewId, CancellationToken cancellationToken)
    {
        return await dbContext.SecondMarkings
            .Include(marking => marking.Marks)
            .Where(marking => marking.BatchReviewId == batchReviewId && !marking.IsSuperseded)
            .OrderBy(marking => marking.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
