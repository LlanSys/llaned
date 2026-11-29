using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Intake.Scripts.Contracts.Repositories;

public interface IScriptRepository : IRepository<Script>
{
    /// <summary>Loads the tracked script aggregate with its pages, answers and exceptions.</summary>
    Task<Script?> LoadAsync(Guid scriptId, CancellationToken cancellationToken);
}
