using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Contracts.Repositories;
using LE.Domain.Features.Grading.Scripts.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Features.Grading.DataContext;
using LE.Persistence.Logging;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Grading;

public sealed class GradingUnitOfWork(
    GradingDBContext context,
    IGradingRunRepository runs,
    IScriptGradeRepository scriptGrades,
    IPublisher publisher,
    ILogger<GradingUnitOfWork> logger)
    : BaseUnitOfWork<GradingDBContext>(context, publisher, logger, context.Clock), IGradingUnitOfWork
{
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<GradingUnitOfWork> _logger = logger;

    public IGradingRunRepository Runs { get; } = runs;

    public IScriptGradeRepository ScriptGrades { get; } = scriptGrades;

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
