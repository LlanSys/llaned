using LE.Domain.Features.Review.Batches.Contracts.Repositories;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Scripts.Contracts.Repositories;
using LE.Domain.Features.Review.SecondMarkings.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Logging;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LE.Persistence.Features.Review;

public sealed class ReviewUnitOfWork(
    ReviewDBContext context,
    IBatchReviewRepository batches,
    IScriptReviewRepository scripts,
    ISecondMarkingRepository secondMarkings,
    IOfflineDeviceRepository offlineDevices,
    IOfflineCheckoutRepository offlineCheckouts,
    IOfflineAuditRepository offlineAudit,
    IOfflineMarkingBlockRepository offlineBlocks,
    IOfflineSyncReceiptRepository offlineReceipts,
    IPublisher publisher,
    ILogger<ReviewUnitOfWork> logger)
    : BaseUnitOfWork<ReviewDBContext>(context, publisher, logger, context.Clock), IReviewUnitOfWork
{
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<ReviewUnitOfWork> _logger = logger;

    public IBatchReviewRepository Batches { get; } = batches;

    public IScriptReviewRepository Scripts { get; } = scripts;

    public ISecondMarkingRepository SecondMarkings { get; } = secondMarkings;

    public IOfflineDeviceRepository OfflineDevices { get; } = offlineDevices;

    public IOfflineCheckoutRepository OfflineCheckouts { get; } = offlineCheckouts;

    public IOfflineAuditRepository OfflineAudit { get; } = offlineAudit;

    public IOfflineMarkingBlockRepository OfflineBlocks { get; } = offlineBlocks;

    public IOfflineSyncReceiptRepository OfflineReceipts { get; } = offlineReceipts;

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (IsConflict(exception))
        {
            Context.ChangeTracker.Clear();
            throw new ReviewConflictException("This was changed since you opened it. The latest version is shown.", exception);
        }
    }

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

    private static bool IsConflict(DbUpdateException exception)
    {
        return exception is DbUpdateConcurrencyException
            || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
