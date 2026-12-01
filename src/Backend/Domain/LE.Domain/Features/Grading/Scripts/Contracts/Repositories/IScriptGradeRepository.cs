using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Grading.Scripts.Contracts.Repositories;

public interface IScriptGradeRepository : IRepository<ScriptGrade>
{
    /// <summary>Loads the tracked script grade with its answers and criterion scores.</summary>
    Task<ScriptGrade?> LoadAsync(Guid scriptGradeId, CancellationToken cancellationToken);
}
