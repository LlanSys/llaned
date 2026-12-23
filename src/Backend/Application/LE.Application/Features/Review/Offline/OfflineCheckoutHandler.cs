using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Taking batches offline, listing the copies and revoking them, from the online Review pages.</summary>
internal sealed class OfflineCheckoutHandler(IReviewUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<TakeBatchOfflineCommand, AppResponse<TakeOfflineResponse>>,
        IRequestHandler<GetOfflineCheckoutsQuery, AppResponse<AcademicPage<OfflineCheckoutResponse>>>,
        IRequestHandler<RevokeOfflineCheckoutCommand, AppResponse<OfflineCheckoutResponse>>
{
    private const string NoticeNeeded = "Read and accept the offline marking notice before your first download.";
    private const string HeldElsewhereCode = "OFFLINE_COPY_HELD";

    public Task<AppResponse<TakeOfflineResponse>> Handle(TakeBatchOfflineCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var actor = request.Actor;

            if (request.IsSupportSession)
            {
                return AppResponses.Failure<TakeOfflineResponse>(AppError.Forbidden("Batches cannot be taken offline in a support session."));
            }

            var review = await unit.Batches.FirstOrDefaultAsync(item => item.Id == request.Request.BatchId || item.BatchId == request.Request.BatchId,
                cancellationToken).ConfigureAwait(false);

            var offering = review is null ? null : await ReviewViews.OfferingAsync(sender, review.CourseOfferingId, actor, cancellationToken).ConfigureAwait(false);

            if (review is null || !ReviewAccessRules.Allows(actor, offering, ReviewCapability.View))
            {
                return AppResponses.NotFound<TakeOfflineResponse>(ReviewViews.BatchNotFound);
            }

            var refusal = await new OfflineEligibility(unit, sender, actor, accountActive: true).RefusalAsync(review, cancellationToken).ConfigureAwait(false);

            if (refusal is not null)
            {
                return AppResponses.Failure<TakeOfflineResponse>(AppError.Forbidden(refusal));
            }

            var firstTime = !await unit.OfflineAudit.AnyAsync(entry => entry.UserId == actor.UserId && entry.Kind == OfflineAuditKind.NoticeAccepted,
                cancellationToken).ConfigureAwait(false);

            if (firstTime && !request.Request.NoticeAccepted)
            {
                return AppResponses.Failure<TakeOfflineResponse>(NoticeNeeded);
            }

            var now = clock.GetUtcNow();
            var held = await unit.OfflineCheckouts.LoadAsync(checkout => checkout.UserId == actor.UserId && checkout.BatchReviewId == review.Id
                && checkout.Status == OfflineCheckoutStatus.Active, cancellationToken).ConfigureAwait(false);

            // Copies whose time is up stop counting; the device can still send what it has once.
            var expired = held.Where(checkout => checkout.CheckExpiry(now)).ToList();
            var holding = held.Where(checkout => checkout.HoldsBatch(now)).ToList();

            // Only the lecturer's own copies are loaded, so the copy in the way is always theirs to end.
            if (holding.Count > 0 && !request.Request.ReplaceOwnCopy)
            {
                return AppResponses.Failure<TakeOfflineResponse>(new AppError(ErrorType.Conflict, HeldElsewhereCode, OfflineMarking.HeldElsewhere));
            }

            foreach (var checkout in expired.Where(item => item.Status == OfflineCheckoutStatus.Revoked))
            {
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Revoked, checkout, actor.UserId, checkout.Reason, now),
                    cancellationToken).ConfigureAwait(false);
            }

            // The old copy ends and the new one is issued in the same save: either both happen or neither does.
            foreach (var checkout in holding)
            {
                checkout.Revoke(OfflineMarking.ReplacedByNewCopy, now);
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Revoked, checkout, actor.UserId, checkout.Reason, now),
                    cancellationToken).ConfigureAwait(false);
            }

            var code = OfflineSecrets.Create();
            var issued = OfflineCheckout.Issue(review.Id, actor.UserId, request.Request.DeviceLabel, OfflineSecrets.Hash(code), now);
            await unit.OfflineCheckouts.CreateAsync(issued, cancellationToken).ConfigureAwait(false);

            if (firstTime)
            {
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.NoticeAccepted(actor.UserId, now), cancellationToken).ConfigureAwait(false);
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Open the offline app within a minute to download the batch.",
                new TakeOfflineResponse(issued.Id, review.Id, code, issued.CodeExpiresAt, issued.ExpiresAt));
        });
    }

    public async Task<AppResponse<AcademicPage<OfflineCheckoutResponse>>> Handle(GetOfflineCheckoutsQuery request, CancellationToken cancellationToken)
    {
        var actor = request.Actor;
        Guid? reviewId = null;

        if (request.BatchId is { } batchId)
        {
            reviewId = await unit.Batches.FirstOrDefaultAsync(query => query.Where(item => item.Id == batchId || item.BatchId == batchId).Select(item => (Guid?)item.Id),
                cancellationToken).ConfigureAwait(false) ?? Guid.Empty;
        }

        IQueryable<OfflineCheckout> Scoped(IQueryable<OfflineCheckout> query)
        {
            var scoped = actor.ManageAll && !request.Mine ? query : query.Where(checkout => checkout.UserId == actor.UserId);

            if (reviewId is { } id)
            {
                scoped = scoped.Where(checkout => checkout.BatchReviewId == id);
            }

            if (request.Current)
            {
                scoped = scoped.Where(checkout => checkout.Status == OfflineCheckoutStatus.Active || checkout.Status == OfflineCheckoutStatus.Expired);
            }

            return scoped;
        }

        var total = await unit.OfflineCheckouts.CountAsync(Scoped, cancellationToken).ConfigureAwait(false);
        var position = ListPaging.Resolve(request.Page, request.PageSize, total);
        var checkouts = await unit.OfflineCheckouts.ListAsync(query => Scoped(query)
            .OrderByDescending(checkout => checkout.IssuedAt).ThenByDescending(checkout => checkout.Id)
            .Skip(position.Skip).Take(position.PageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<OfflineCheckoutResponse>(await DescribeAsync(checkouts, cancellationToken).ConfigureAwait(false),
            total, position.Page, position.PageSize));
    }

    public Task<AppResponse<OfflineCheckoutResponse>> Handle(RevokeOfflineCheckoutCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var checkout = await unit.OfflineCheckouts.FindByIdAsync(request.CheckoutId, cancellationToken).ConfigureAwait(false);

            if (checkout is null || (!request.Actor.ManageAll && !checkout.BelongsTo(request.Actor.UserId)))
            {
                return AppResponses.NotFound<OfflineCheckoutResponse>(OfflineStates.CopyNotFound);
            }

            var now = clock.GetUtcNow();
            var reason = string.IsNullOrWhiteSpace(request.Request.Reason)
                ? checkout.BelongsTo(request.Actor.UserId) ? "You revoked this copy from the Review page." : "An administrator revoked this copy."
                : request.Request.Reason;

            checkout.Revoke(reason, now);
            await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Revoked, checkout, request.Actor.UserId, checkout.Reason, now),
                cancellationToken).ConfigureAwait(false);

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Revoked. The device deletes the copy when it next connects.", (await DescribeAsync([checkout], cancellationToken)
                .ConfigureAwait(false))[0]);
        });
    }

    private async Task<IReadOnlyList<OfflineCheckoutResponse>> DescribeAsync(IReadOnlyList<OfflineCheckout> checkouts, CancellationToken cancellationToken)
    {
        var reviewIds = checkouts.Select(checkout => checkout.BatchReviewId).Distinct().ToList();
        var deviceIds = checkouts.Where(checkout => checkout.DeviceId is not null).Select(checkout => checkout.DeviceId!.Value).Distinct().ToList();

        var reviews = reviewIds.Count == 0
            ? []
            : (await unit.Batches.ListAsync(query => query.Where(review => reviewIds.Contains(review.Id))
                .Select(review => new { review.Id, review.BatchId, review.ExamId, review.CourseOfferingId }), cancellationToken).ConfigureAwait(false))
                .ToDictionary(review => review.Id);

        var devices = deviceIds.Count == 0
            ? []
            : (await unit.OfflineDevices.ListAsync(query => query.Where(device => deviceIds.Contains(device.Id)).Select(device => new { device.Id, device.Label }),
                cancellationToken).ConfigureAwait(false)).ToDictionary(device => device.Id, device => device.Label);

        var titles = await ReviewViews.ExamTitlesAsync(sender, reviews.Values.Select(review => review.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        // Course codes are labels only; the offering lookup grants nothing here.
        var courses = await ReviewViews.OfferingsAsync(sender, reviews.Values.Select(review => review.CourseOfferingId).Distinct().ToList(), string.Empty,
            cancellationToken).ConfigureAwait(false);

        var sittings = await ReviewViews.SittingsAsync(sender, reviews.Values.Select(review => review.BatchId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var now = clock.GetUtcNow();
        return checkouts.Select(checkout =>
        {
            var review = reviews.GetValueOrDefault(checkout.BatchReviewId);
            var sitting = review is null ? null : sittings.GetValueOrDefault(review.BatchId);
            var label = checkout.DeviceId is { } deviceId ? devices.GetValueOrDefault(deviceId) ?? checkout.DeviceLabel : checkout.DeviceLabel;
            var status = checkout.Status == OfflineCheckoutStatus.Active && checkout.IsCollected && checkout.ExpiresAt <= now
                ? nameof(OfflineCheckoutStatus.Expired)
                : checkout.Status.ToString();

            return new OfflineCheckoutResponse(checkout.Id, checkout.BatchReviewId, review?.BatchId ?? Guid.Empty,
                review is null ? "Exam" : titles.GetValueOrDefault(review.ExamId) ?? "Exam",
                review is null ? string.Empty : courses.GetValueOrDefault(review.CourseOfferingId)?.CourseCode ?? string.Empty, checkout.UserId, label,
                checkout.IssuedAt, checkout.ExpiresAt, checkout.LastSyncAt, status, checkout.Reason, sitting?.Source, sitting?.SittingDate, sitting?.DueAt);
        }).ToList();
    }
}
