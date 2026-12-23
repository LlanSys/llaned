using LE.Domain.Features.Review.Batches.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Scripts.Contracts.Repositories;
using LE.Domain.Features.Review.SecondMarkings.Contracts.Repositories;
using LE.Domain.Shared.Contracts;

namespace LE.Domain.Features.Review.Contracts;

public interface IReviewUnitOfWork : ITransactionalUnitOfWork
{
    IBatchReviewRepository Batches
    {
        get;
    }

    IScriptReviewRepository Scripts
    {
        get;
    }

    ISecondMarkingRepository SecondMarkings
    {
        get;
    }

    IOfflineDeviceRepository OfflineDevices
    {
        get;
    }

    IOfflineCheckoutRepository OfflineCheckouts
    {
        get;
    }

    IOfflineAuditRepository OfflineAudit
    {
        get;
    }

    IOfflineMarkingBlockRepository OfflineBlocks
    {
        get;
    }

    IOfflineSyncReceiptRepository OfflineReceipts
    {
        get;
    }

    /// <summary>
    /// Saves every tracked change. When another user saved first, forgets the tracked changes and raises
    /// <see cref="Common.ReviewConflictException"/>.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Publishes domain events collected by committed saves, then clears them.</summary>
    Task PublishCommittedEventsAsync(CancellationToken cancellationToken);
}
