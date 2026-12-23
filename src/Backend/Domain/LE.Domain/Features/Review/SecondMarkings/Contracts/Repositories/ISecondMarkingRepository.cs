using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.SecondMarkings.Contracts.Repositories;

public interface ISecondMarkingRepository : IRepository<SecondMarking>
{
    /// <summary>Loads the tracked current second marking of a script with its marks; superseded ones are left out.</summary>
    Task<SecondMarking?> LoadForScriptAsync(Guid scriptReviewId, CancellationToken cancellationToken);

    /// <summary>Loads the tracked current second markings of a batch review with their marks.</summary>
    Task<IReadOnlyList<SecondMarking>> LoadForBatchAsync(Guid batchReviewId, CancellationToken cancellationToken);
}
