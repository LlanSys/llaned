using LE.Application.Features.Review.Common;
using LE.Domain.Features.Grading.Runs.Events;
using LE.Domain.Features.Review.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.Review.Batches;

/// <summary>
/// Opens the review when a grading run finishes and gives untouched scripts their new suggestions. A failure here is
/// logged and never undoes the grading; opening the Review page creates or updates the review again.
/// </summary>
internal sealed partial class GradingRunCompletedHandler(IReviewUnitOfWork unit, ISender sender, ILogger<GradingRunCompletedHandler> logger)
    : INotificationHandler<GradingRunCompletedEvent>
{
    public async Task Handle(GradingRunCompletedEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        try
        {
            await ReviewSync.EnsureAsync(unit, sender, notification.BatchId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, notification.BatchId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Opening the review for batch {BatchId} failed; opening the Review page tries again.")]
    private static partial void LogFailed(ILogger logger, Guid batchId, Exception exception);
}
