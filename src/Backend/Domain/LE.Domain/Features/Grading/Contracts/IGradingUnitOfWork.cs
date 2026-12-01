using LE.Domain.Features.Grading.Runs.Contracts.Repositories;
using LE.Domain.Features.Grading.Scripts.Contracts.Repositories;
using LE.Domain.Shared.Contracts;

namespace LE.Domain.Features.Grading.Contracts;

public interface IGradingUnitOfWork : ITransactionalUnitOfWork
{
    IGradingRunRepository Runs
    {
        get;
    }

    IScriptGradeRepository ScriptGrades
    {
        get;
    }

    /// <summary>Publishes domain events collected by committed saves, then clears them.</summary>
    Task PublishCommittedEventsAsync(CancellationToken cancellationToken);
}
