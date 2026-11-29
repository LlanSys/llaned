using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Batches.Contracts.Repositories;
using LE.Domain.Features.Intake.Scripts.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Logging;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Intake;

public sealed class IntakeUnitOfWork(
    IntakeDBContext context,
    IIntakeBatchRepository batches,
    IScriptRepository scripts,
    IPublisher publisher,
    ILogger<IntakeUnitOfWork> logger)
    : BaseUnitOfWork<IntakeDBContext>(context, publisher, logger, context.Clock), IIntakeUnitOfWork
{
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<IntakeUnitOfWork> _logger = logger;

    public IIntakeBatchRepository Batches { get; } = batches;

    public IScriptRepository Scripts { get; } = scripts;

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
