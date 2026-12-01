using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Intake.Batches.Events;
using LE.Domain.Shared.Contracts.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.Grading.Runs;

/// <summary>
/// Queues a run when Intake reports a batch ready for grading, once per batch and scheme version. A failure here is
/// logged and never undoes Intake's committed work; a lecturer can still start the run by hand.
/// </summary>
internal sealed partial class BatchReadyForGradingHandler(
    IGradingUnitOfWork unit,
    ISender sender,
    IGradingModel model,
    TimeProvider clock,
    ILogger<BatchReadyForGradingHandler> logger) : INotificationHandler<BatchReadyForGradingEvent>
{
    public async Task Handle(BatchReadyForGradingEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        try
        {
            var exists = await unit.Runs.AnyAsync(run => run.BatchId == notification.BatchId && run.SchemeVersion == notification.SchemeVersion
                && run.Status != GradingRunStatus.Cancelled, cancellationToken).ConfigureAwait(false);

            if (exists)
            {
                return;
            }

            var batch = await GradingRunFactory.ReadBatchAsync(sender, notification.BatchId, cancellationToken).ConfigureAwait(false);

            if (batch is null)
            {
                return;
            }

            var (run, problem) = await GradingRunFactory.CreateAsync(unit, batch, batch.SchemeVersion, GradingTrigger.BatchReady, model.Provider,
                model.Model, ICurrentActorProvider.SystemActor, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);

            if (run is null)
            {
                LogSkipped(logger, notification.BatchId, problem ?? string.Empty);
                return;
            }

            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            LogQueued(logger, run.Id, notification.BatchId, run.TotalScripts);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, notification.BatchId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Grading run {RunId} queued for batch {BatchId} with {Scripts} scripts.")]
    private static partial void LogQueued(ILogger logger, Guid runId, Guid batchId, int scripts);

    [LoggerMessage(Level = LogLevel.Information, Message = "Grading was not queued for batch {BatchId}: {Reason}")]
    private static partial void LogSkipped(ILogger logger, Guid batchId, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Queueing grading for batch {BatchId} failed; a lecturer can start it by hand.")]
    private static partial void LogFailed(ILogger logger, Guid batchId, Exception exception);
}
