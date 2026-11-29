using LE.Domain.Features.Intake.Batches.Contracts.Repositories;
using LE.Domain.Features.Intake.Scripts.Contracts.Repositories;
using LE.Domain.Shared.Contracts;

namespace LE.Domain.Features.Intake.Contracts;

public interface IIntakeUnitOfWork : ITransactionalUnitOfWork
{
    IIntakeBatchRepository Batches
    {
        get;
    }

    IScriptRepository Scripts
    {
        get;
    }

    /// <summary>Publishes domain events collected by committed saves, then clears them.</summary>
    Task PublishCommittedEventsAsync(CancellationToken cancellationToken);
}
