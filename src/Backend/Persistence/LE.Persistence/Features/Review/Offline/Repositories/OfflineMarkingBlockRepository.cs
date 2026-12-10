using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Offline.Repositories;

public sealed class OfflineMarkingBlockRepository(ReviewDBContext dbContext) : Repository<OfflineMarkingBlock>(dbContext), IOfflineMarkingBlockRepository
{
    public Task<OfflineMarkingBlock?> LoadForUserAsync(string userId, CancellationToken cancellationToken)
    {
        return dbContext.OfflineMarkingBlocks.FirstOrDefaultAsync(block => block.UserId == userId, cancellationToken);
    }
}
