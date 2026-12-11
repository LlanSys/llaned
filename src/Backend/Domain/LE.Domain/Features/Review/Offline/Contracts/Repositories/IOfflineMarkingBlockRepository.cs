using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Offline.Contracts.Repositories;

public interface IOfflineMarkingBlockRepository : IRepository<OfflineMarkingBlock>
{
    /// <summary>Loads the tracked, current block of one lecturer.</summary>
    Task<OfflineMarkingBlock?> LoadForUserAsync(string userId, CancellationToken cancellationToken);
}
