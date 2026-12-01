using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.Assessment.Schemes.Events;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Shared.Contracts.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.Grading.Runs;

/// <summary>
/// When an exam's marking scheme is revised, every batch with a completed run on an earlier version is queued for a
/// SchemeRevised run on the new version. Earlier grades stay as history. Failures are logged, never thrown back into
/// Assessment's committed revision.
/// </summary>
internal sealed partial class MarkingSchemeRevisedHandler(
    IGradingUnitOfWork unit,
    ISender sender,
    IGradingModel model,
    TimeProvider clock,
    ILogger<MarkingSchemeRevisedHandler> logger) : INotificationHandler<MarkingSchemeRevisedEvent>
{
    public async Task Handle(MarkingSchemeRevisedEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        try
        {
            var batchIds = await unit.Runs.ListAsync(query => query
                .Where(run => run.ExamId == notification.ExamId && run.SchemeVersion < notification.Version
                    && (run.Status == GradingRunStatus.Completed || run.Status == GradingRunStatus.CompletedWithReview))
                .Select(run => run.BatchId)
                .Distinct(), cancellationToken).ConfigureAwait(false);

            var queued = 0;

            foreach (var batchId in batchIds)
            {
                var exists = await unit.Runs.AnyAsync(run => run.BatchId == batchId && run.SchemeVersion >= notification.Version
                    && run.Status != GradingRunStatus.Cancelled, cancellationToken).ConfigureAwait(false);

                var batch = exists ? null : await GradingRunFactory.ReadBatchAsync(sender, batchId, cancellationToken).ConfigureAwait(false);

                if (batch is null)
                {
                    continue;
                }

                var (run, problem) = await GradingRunFactory.CreateAsync(unit, batch, notification.Version, GradingTrigger.SchemeRevised, model.Provider,
                    model.Model, ICurrentActorProvider.SystemActor, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);

                if (run is null)
                {
                    LogSkipped(logger, batchId, problem ?? string.Empty);
                    continue;
                }

                queued++;
            }

            if (queued > 0)
            {
                await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
                LogQueued(logger, queued, notification.ExamId, notification.Version);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, notification.ExamId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Queued {Runs} re-grading runs for exam {ExamId} on scheme version {Version}.")]
    private static partial void LogQueued(ILogger logger, int runs, Guid examId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Re-grading was not queued for batch {BatchId}: {Reason}")]
    private static partial void LogSkipped(ILogger logger, Guid batchId, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Queueing re-grading for exam {ExamId} failed; lecturers can start runs by hand.")]
    private static partial void LogFailed(ILogger logger, Guid examId, Exception exception);
}
