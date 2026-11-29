using LE.Domain.Features.Assessment.Contracts;
using LE.Domain.Features.Assessment.Exams.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Persistence.Logging;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Assessment;

public sealed class AssessmentUnitOfWork(
    AssessmentDBContext context,
    IExamRepository exams,
    IPublisher publisher,
    ILogger<AssessmentUnitOfWork> logger)
    : BaseUnitOfWork<AssessmentDBContext>(context, publisher, logger, context.Clock), IAssessmentUnitOfWork
{
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<AssessmentUnitOfWork> _logger = logger;

    public IExamRepository Exams { get; } = exams;

    public async Task PublishCommittedEventsAsync(CancellationToken cancellationToken)
    {
        var events = Context.GetCollectedDomainEvents().ToArray();
        Context.ClearCollectedDomainEvents();

        foreach (var domainEvent in events)
        {
            await _publisher.Publish(domainEvent, cancellationToken).ConfigureAwait(false);
        }

        PersistenceLogDefinitions.LogEventsPublished(_logger, events.Length);
    }
}
