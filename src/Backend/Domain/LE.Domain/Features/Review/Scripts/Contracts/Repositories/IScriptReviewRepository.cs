using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Scripts.Contracts.Repositories;

public interface IScriptReviewRepository : IRepository<ScriptReview>
{
    /// <summary>Loads the tracked script review with its answers.</summary>
    Task<ScriptReview?> LoadAsync(Guid scriptReviewId, CancellationToken cancellationToken);

    /// <summary>Loads every tracked script review of a batch review with its answers.</summary>
    Task<IReadOnlyList<ScriptReview>> LoadForBatchAsync(Guid batchReviewId, CancellationToken cancellationToken);
}
