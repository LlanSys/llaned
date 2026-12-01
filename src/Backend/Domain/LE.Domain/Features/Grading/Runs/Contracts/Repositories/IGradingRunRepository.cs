using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Grading.Runs.Contracts.Repositories;

public interface IGradingRunRepository : IRepository<GradingRun>
{
    /// <summary>Loads the tracked run.</summary>
    Task<GradingRun?> LoadAsync(Guid runId, CancellationToken cancellationToken);
}
