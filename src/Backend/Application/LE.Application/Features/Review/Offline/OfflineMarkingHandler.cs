using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Review.Common;
using LE.Application.Features.Review.Scripts;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// The device side of offline marking: the bundle, page images, sync and return. Every call first rechecks the copy:
/// expiry, then the lecturer's live access (see <see cref="OfflineEligibility"/>). A copy that fails is revoked and the
/// device is told to wipe it. Changes go through the same commands as the online page, so every review rule holds.
/// </summary>
internal sealed class OfflineMarkingHandler(IReviewUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<GetOfflineBundleQuery, AppResponse<OfflineBundleResponse>>,
        IRequestHandler<GetOfflinePageQuery, AppResponse<GradingImageFile>>,
        IRequestHandler<SyncOfflineCommand, AppResponse<OfflineSyncResponse>>,
        IRequestHandler<ReturnOfflineCheckoutCommand, AppResponse<OfflineCheckoutStateResponse>>
{
    private const string NotOnDevice = "This offline copy is not on this device.";
    private const string NotInBatch = "This script is not part of the offline batch.";

    public Task<AppResponse<OfflineBundleResponse>> Handle(GetOfflineBundleQuery request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var now = clock.GetUtcNow();
            var checkout = await LoadOwnAsync(request.Device, request.CheckoutId, now, cancellationToken).ConfigureAwait(false);

            if (checkout is null)
            {
                return AppResponses.NotFound<OfflineBundleResponse>(OfflineStates.CopyNotFound);
            }

            await EnforceAsync([checkout], request.Device, now, cancellationToken).ConfigureAwait(false);

            if (checkout.Status != OfflineCheckoutStatus.Active)
            {
                await NoteWipeAsync(checkout, now, cancellationToken).ConfigureAwait(false);
                await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
                return AppResponses.Success(new OfflineBundleResponse(OfflineStates.Of(checkout), null, []));
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            var actor = request.Device.Actor;
            var review = await unit.Batches.FirstOrDefaultAsync(item => item.Id == checkout.BatchReviewId, cancellationToken).ConfigureAwait(false);

            // The same refresh as opening the batch online: late scripts join and new grades arrive first.
            review = review is null ? null : await ReviewSync.EnsureAsync(unit, sender, review.BatchId, cancellationToken).ConfigureAwait(false);

            if (review is null)
            {
                return AppResponses.NotFound<OfflineBundleResponse>(ReviewViews.BatchNotFound);
            }

            var offering = await ReviewViews.OfferingAsync(sender, review.CourseOfferingId, actor, cancellationToken).ConfigureAwait(false);
            var batch = await ReviewViews.BatchDetailAsync(unit, sender, review, offering, actor, cancellationToken).ConfigureAwait(false);
            var scripts = ReviewViews.InOrder((await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false))
                .Where(script => !script.IsExcluded)).ToList();

            var details = await ReviewViews.ScriptDetailsAsync(unit, sender, scripts, review, offering, actor, cancellationToken).ConfigureAwait(false);

            await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Downloaded, checkout, actor.UserId,
                details.Count == 1 ? "1 script" : $"{details.Count} scripts", now), cancellationToken).ConfigureAwait(false);

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(new OfflineBundleResponse(OfflineStates.Of(checkout), batch, details));
        });
    }

    public async Task<AppResponse<GradingImageFile>> Handle(GetOfflinePageQuery request, CancellationToken cancellationToken)
    {
        var refused = await ReviewOutcome.RunAsync(async () =>
        {
            var now = clock.GetUtcNow();
            var checkout = await LoadOwnAsync(request.Device, request.CheckoutId, now, cancellationToken).ConfigureAwait(false);

            if (checkout is null)
            {
                return AppResponses.NotFound<bool>(OfflineStates.CopyNotFound);
            }

            await EnforceAsync([checkout], request.Device, now, cancellationToken).ConfigureAwait(false);
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);

            if (checkout.Status != OfflineCheckoutStatus.Active)
            {
                return AppResponses.Failure<bool>(AppError.Forbidden(checkout.Reason ?? "This offline copy can no longer download pages."));
            }

            return await unit.Scripts.AnyAsync(script => script.Id == request.ScriptReviewId && script.BatchReviewId == checkout.BatchReviewId,
                cancellationToken).ConfigureAwait(false)
                ? AppResponses.Success(true)
                : AppResponses.NotFound<bool>(ReviewViews.ScriptNotFound);
        }).ConfigureAwait(false);

        if (!refused.IsSuccess)
        {
            return AppResponses.Failure<GradingImageFile>(refused.Error ?? AppError.Unexpected());
        }

        return await sender.Send(new GetReviewScriptPageQuery(request.Device.Actor, request.ScriptReviewId, request.PageNumber), cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<AppResponse<OfflineCheckoutStateResponse>> Handle(ReturnOfflineCheckoutCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var now = clock.GetUtcNow();
            var checkout = await LoadOwnAsync(request.Device, request.CheckoutId, now, cancellationToken).ConfigureAwait(false);

            if (checkout is null)
            {
                return AppResponses.NotFound<OfflineCheckoutStateResponse>(OfflineStates.CopyNotFound);
            }

            // Returning only gives access up, so it needs no access check, and returning twice is harmless.
            if (checkout.CanSync)
            {
                checkout.Return(now);
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Returned, checkout, request.Device.UserId, null, now),
                    cancellationToken).ConfigureAwait(false);
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Returned. Remove the copy from this device.", OfflineStates.Of(checkout));
        });
    }

    public Task<AppResponse<OfflineSyncResponse>> Handle(SyncOfflineCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var now = clock.GetUtcNow();
            var deviceActor = request.Device;
            var device = await unit.OfflineDevices.FindByIdAsync(deviceActor.DeviceId, cancellationToken).ConfigureAwait(false);

            if (device is null || !device.BelongsTo(deviceActor.UserId))
            {
                return AppResponses.Failure<OfflineSyncResponse>(AppError.Unauthorized("Take the batch offline again on this device."));
            }

            device.Seen(now);
            var asked = request.Request.CheckoutIds.ToHashSet();
            var wiped = request.Request.WipedCheckoutIds.ToHashSet();
            var mentioned = request.Request.Changes.Select(change => change.CheckoutId).Concat(asked).Concat(wiped).Distinct().ToList();

            // Only this device's copies: a copy on another device, or another lecturer's, is never touched from here.
            var checkouts = await unit.OfflineCheckouts.LoadAsync(checkout => checkout.DeviceId == deviceActor.DeviceId
                && (checkout.Status == OfflineCheckoutStatus.Active || checkout.Status == OfflineCheckoutStatus.Expired || mentioned.Contains(checkout.Id)),
                cancellationToken).ConfigureAwait(false);

            await EnforceAsync(checkouts, deviceActor, now, cancellationToken).ConfigureAwait(false);

            foreach (var checkout in checkouts.Where(item => wiped.Contains(item.Id) && item.RecordWiped(now)))
            {
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Wiped, checkout, deviceActor.UserId, null, now),
                    cancellationToken).ConfigureAwait(false);
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);

            var byId = checkouts.ToDictionary(checkout => checkout.Id);
            var results = new List<OfflineChangeResultResponse>(request.Request.Changes.Count);
            var tally = new Dictionary<Guid, SyncTally>();

            foreach (var change in request.Request.Changes)
            {
                var result = await ApplyAsync(change, byId.GetValueOrDefault(change.CheckoutId), deviceActor.Actor, now, cancellationToken).ConfigureAwait(false);
                results.Add(result);

                if (byId.ContainsKey(change.CheckoutId))
                {
                    tally[change.CheckoutId] = tally.GetValueOrDefault(change.CheckoutId, new SyncTally()).Add(result.Outcome);
                }
            }

            // A conflict while applying forgets tracked state, so the copies are read again before they are updated.
            var ids = checkouts.Select(checkout => checkout.Id).ToList();
            var fresh = ids.Count == 0 ? [] : await unit.OfflineCheckouts.LoadAsync(checkout => ids.Contains(checkout.Id), cancellationToken).ConfigureAwait(false);
            var states = new List<OfflineCheckoutStateResponse>(fresh.Count);

            foreach (var checkout in fresh)
            {
                if (checkout.CanSync && (tally.ContainsKey(checkout.Id) || asked.Contains(checkout.Id)))
                {
                    await RecordSyncAsync(checkout, tally.GetValueOrDefault(checkout.Id), deviceActor.UserId, now, cancellationToken).ConfigureAwait(false);
                }

                await NoteWipeAsync(checkout, now, cancellationToken).ConfigureAwait(false);
                states.Add(OfflineStates.Of(checkout));
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(new OfflineSyncResponse(results, states));
        });
    }

    private async Task<OfflineChangeResultResponse> ApplyAsync(
        OfflineChangeRequest change,
        OfflineCheckout? checkout,
        ReviewActor actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (checkout is null)
        {
            return Result(change, OfflineMarking.Refused, NotOnDevice);
        }

        var known = await unit.OfflineReceipts.FirstOrDefaultAsync(query => query
            .Where(receipt => receipt.CheckoutId == checkout.Id && receipt.IdempotencyKey == change.IdempotencyKey)
            .Select(receipt => new { receipt.ResultVersion }), cancellationToken).ConfigureAwait(false);

        if (known is not null)
        {
            return Result(change, OfflineMarking.AlreadyApplied, null, known.ResultVersion);
        }

        if (!checkout.CanSync)
        {
            return Result(change, OfflineMarking.Refused, checkout.Reason ?? "This offline copy has ended.");
        }

        var script = await unit.Scripts.FirstOrDefaultAsync(query => query.Where(item => item.Id == change.ScriptId)
            .Select(item => new { item.BatchReviewId, item.RowVersion }), cancellationToken).ConfigureAwait(false);

        if (script is null || script.BatchReviewId != checkout.BatchReviewId)
        {
            return Result(change, OfflineMarking.Refused, NotInBatch);
        }

        var current = Convert.ToBase64String(script.RowVersion);

        // Several changes made on one downloaded version chain: each applies while only this copy changed the script since.
        var onCurrent = string.Equals(change.ScriptRowVersion, current, StringComparison.Ordinal)
            || await unit.OfflineReceipts.AnyAsync(receipt => receipt.CheckoutId == checkout.Id && receipt.ScriptReviewId == change.ScriptId
                && receipt.SubmittedVersion == change.ScriptRowVersion && receipt.ResultVersion == current, cancellationToken).ConfigureAwait(false);

        if (!onCurrent)
        {
            return await ConflictAsync(change, actor, cancellationToken).ConfigureAwait(false);
        }

        // Staged first, so the change and its receipt are saved together by the review command.
        var receipt = OfflineSyncReceipt.Record(checkout.Id, change.IdempotencyKey, change.ScriptId, change.ScriptRowVersion, now);
        await unit.OfflineReceipts.CreateAsync(receipt, cancellationToken).ConfigureAwait(false);

        var outcome = change.Kind switch
        {
            OfflineMarking.SaveAnswer => await sender.Send(new SaveAnswerCommand(actor, change.ScriptId, change.AnswerId ?? Guid.Empty, new SaveAnswerRequest
            {
                Mark = change.Mark,
                InternalReason = change.InternalReason,
                StudentComment = change.StudentComment,
                RowVersion = current
            }), cancellationToken).ConfigureAwait(false),
            OfflineMarking.ApproveScript => await sender.Send(new ApproveScriptCommand(actor, change.ScriptId,
                new SharedKernel.Features.Review.Common.Dtos.ReviewChangeRequest { RowVersion = current }), cancellationToken).ConfigureAwait(false),
            _ => AppResponses.Failure<ReviewScriptDetailResponse>("A change is SaveAnswer or ApproveScript.")
        };

        if (outcome is { IsSuccess: true, Data: { } saved })
        {
            receipt.Completed(saved.RowVersion);

            try
            {
                await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (ReviewConflictException)
            {
                // The change and its receipt are saved; only the version it produced is lost. Later changes made on the
                // same version then come back as conflicts, which the lecturer resolves. Nothing is applied twice.
            }

            return Result(change, OfflineMarking.Applied, null, saved.RowVersion, saved);
        }

        unit.OfflineReceipts.Discard(receipt);

        if (outcome.Error?.Type == ErrorType.Conflict)
        {
            return await ConflictAsync(change, actor, cancellationToken).ConfigureAwait(false);
        }

        var message = outcome.Error?.ValidationErrors?.Values.SelectMany(errors => errors).FirstOrDefault() ?? outcome.Error?.Message ?? outcome.Message;
        return Result(change, OfflineMarking.Refused, message ?? "This change was refused.");
    }

    private async Task<OfflineChangeResultResponse> ConflictAsync(OfflineChangeRequest change, ReviewActor actor, CancellationToken cancellationToken)
    {
        var theirs = (await sender.Send(new GetReviewScriptQuery(actor, change.ScriptId), cancellationToken).ConfigureAwait(false)).Data;
        return Result(change, OfflineMarking.Conflict, "Someone changed this script since you downloaded it.", theirs?.RowVersion, theirs);
    }

    private static OfflineChangeResultResponse Result(
        OfflineChangeRequest change,
        string outcome,
        string? message,
        string? version = null,
        ReviewScriptDetailResponse? script = null)
    {
        return new OfflineChangeResultResponse(change.IdempotencyKey, change.CheckoutId, change.ScriptId, outcome, message, version, script);
    }

    /// <summary>The tracked copy if it is on the calling device; records that the device was seen.</summary>
    private async Task<OfflineCheckout?> LoadOwnAsync(OfflineDeviceActor device, Guid checkoutId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var checkout = await unit.OfflineCheckouts.FindByIdAsync(checkoutId, cancellationToken).ConfigureAwait(false);

        if (checkout is null || !checkout.IsOn(device.DeviceId) || !checkout.BelongsTo(device.UserId))
        {
            return null;
        }

        var known = await unit.OfflineDevices.FindByIdAsync(device.DeviceId, cancellationToken).ConfigureAwait(false);
        known?.Seen(now);
        return checkout;
    }

    /// <summary>Expires copies whose time is up and revokes those the lecturer may no longer hold, with the reason.</summary>
    private async Task EnforceAsync(IReadOnlyCollection<OfflineCheckout> checkouts, OfflineDeviceActor device, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var eligibility = new OfflineEligibility(unit, sender, device.Actor, device.AccountActive);

        foreach (var checkout in checkouts.Where(item => item.CanSync))
        {
            checkout.CheckExpiry(now);

            if (!checkout.CanSync)
            {
                continue;
            }

            var review = await unit.Batches.FirstOrDefaultAsync(item => item.Id == checkout.BatchReviewId, cancellationToken).ConfigureAwait(false);
            var refusal = await eligibility.RefusalAsync(review, cancellationToken).ConfigureAwait(false);

            if (refusal is not null)
            {
                checkout.Revoke(refusal, now);
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Revoked, checkout, ICurrentActorProvider.SystemActor, refusal, now),
                    cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task RecordSyncAsync(OfflineCheckout checkout, SyncTally? tally, string userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var renewed = checkout.RecordSync(now);

        if (tally is { } counts)
        {
            await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.Synced(checkout, userId, counts.Applied, counts.Conflicted, counts.Refused, now),
                cancellationToken).ConfigureAwait(false);
        }

        var kind = renewed ? OfflineAuditKind.Renewed : OfflineAuditKind.Returned;
        var detail = renewed ? $"Until {checkout.ExpiresAt:yyyy-MM-dd HH:mm} UTC" : checkout.Reason;
        await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(kind, checkout, userId, detail, now), cancellationToken).ConfigureAwait(false);
    }

    private async Task NoteWipeAsync(OfflineCheckout checkout, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (checkout.RecordWipeSent(now))
        {
            await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.WipeSent, checkout, ICurrentActorProvider.SystemActor, checkout.Reason, now),
                cancellationToken).ConfigureAwait(false);
        }
    }

    private readonly record struct SyncTally(int Applied, int Conflicted, int Refused)
    {
        public SyncTally Add(string outcome)
        {
            return outcome switch
            {
                OfflineMarking.Applied or OfflineMarking.AlreadyApplied => this with { Applied = Applied + 1 },
                OfflineMarking.Conflict => this with { Conflicted = Conflicted + 1 },
                _ => this with { Refused = Refused + 1 }
            };
        }
    }
}
