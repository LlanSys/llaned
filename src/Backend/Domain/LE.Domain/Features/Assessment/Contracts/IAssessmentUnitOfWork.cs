using LE.Domain.Features.Assessment.Exams.Contracts.Repositories;
using LE.Domain.Shared.Contracts;

namespace LE.Domain.Features.Assessment.Contracts;

public interface IAssessmentUnitOfWork : ITransactionalUnitOfWork
{
    IExamRepository Exams { get; }

    /// <summary>Publishes domain events collected by committed saves, then clears them.</summary>
    Task PublishCommittedEventsAsync(CancellationToken cancellationToken);
}
