using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Intake.Batches.Contracts.Repositories;

public interface IIntakeBatchRepository : IRepository<IntakeBatch>
{
    /// <summary>Loads the tracked batch.</summary>
    Task<IntakeBatch?> LoadAsync(Guid batchId, CancellationToken cancellationToken);
}
