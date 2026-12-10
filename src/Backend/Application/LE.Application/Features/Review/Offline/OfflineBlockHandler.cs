using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>The list of lecturers blocked from offline marking, kept by review.manage-all.</summary>
internal sealed class OfflineBlockHandler(IReviewUnitOfWork unit, TimeProvider clock)
    : IRequestHandler<GetOfflineBlocksQuery, AppResponse<IReadOnlyList<OfflineBlockResponse>>>,
        IRequestHandler<BlockOfflineMarkingCommand, AppResponse<OfflineBlockResponse>>,
        IRequestHandler<UnblockOfflineMarkingCommand, AppResponse<bool>>
{
    public async Task<AppResponse<IReadOnlyList<OfflineBlockResponse>>> Handle(GetOfflineBlocksQuery request, CancellationToken cancellationToken)
    {
        var blocks = await unit.OfflineBlocks.ListAsync(query => query.OrderBy(block => block.UserId)
            .Select(block => new OfflineBlockResponse(block.UserId, block.BlockedBy, block.BlockedAt, block.Reason)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<OfflineBlockResponse>>(blocks);
    }

    public Task<AppResponse<OfflineBlockResponse>> Handle(BlockOfflineMarkingCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var userId = request.Request.UserId.Trim();
            var block = await unit.OfflineBlocks.LoadForUserAsync(userId, cancellationToken).ConfigureAwait(false);
            var now = clock.GetUtcNow();

            if (block is null)
            {
                block = OfflineMarkingBlock.Create(userId, request.Actor.UserId, request.Request.Reason, now);
                await unit.OfflineBlocks.CreateAsync(block, cancellationToken).ConfigureAwait(false);
            }

            // Their copies end now rather than at the next sync, so the Review pages show it at once.
            var copies = await unit.OfflineCheckouts.LoadAsync(checkout => checkout.UserId == userId
                && (checkout.Status == OfflineCheckoutStatus.Active || checkout.Status == OfflineCheckoutStatus.Expired), cancellationToken).ConfigureAwait(false);

            foreach (var checkout in copies)
            {
                checkout.Revoke(OfflineEligibility.Blocked, now);
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Revoked, checkout, request.Actor.UserId, checkout.Reason, now),
                    cancellationToken).ConfigureAwait(false);
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Blocked from offline marking.", new OfflineBlockResponse(block.UserId, block.BlockedBy, block.BlockedAt, block.Reason));
        });
    }

    public Task<AppResponse<bool>> Handle(UnblockOfflineMarkingCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var block = await unit.OfflineBlocks.LoadForUserAsync(request.UserId.Trim(), cancellationToken).ConfigureAwait(false);

            if (block is null)
            {
                return AppResponses.NotFound<bool>("This lecturer is not blocked.");
            }

            block.MarkAsDeleted(request.Actor.UserId, clock.GetUtcNow());
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Offline marking allowed again.", true);
        });
    }
}
