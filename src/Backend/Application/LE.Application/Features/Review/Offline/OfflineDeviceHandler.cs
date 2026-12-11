using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// Device sign-in: the one-time code becomes a device token and a wipe report key, a device token names its device, and a
/// wipe report key ends that device's copies after five wrong PINs deleted them.
/// </summary>
internal sealed class OfflineDeviceHandler(IReviewUnitOfWork unit, TimeProvider clock)
    : IRequestHandler<ExchangeOfflineCodeCommand, AppResponse<ExchangeOfflineCodeResponse>>,
        IRequestHandler<FindOfflineDeviceQuery, AppResponse<OfflineDeviceIdentity>>,
        IRequestHandler<ReportOfflineWipeCommand, AppResponse<OfflineWipeReportResponse>>
{
    private const string LinkExpired = "This offline link has expired or was already used. Take the batch offline again.";
    private const string UnknownWipeKey = "This wipe report is not recognised.";

    public Task<AppResponse<ExchangeOfflineCodeResponse>> Handle(ExchangeOfflineCodeCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var now = clock.GetUtcNow();
            var codeHash = OfflineSecrets.Hash(request.Request.Code.Trim());
            var matches = await unit.OfflineCheckouts.LoadAsync(item => item.CodeHash == codeHash, cancellationToken).ConfigureAwait(false);
            var checkout = matches.Count > 0 ? matches[0] : null;

            if (checkout is null || checkout.IsCollected || now >= checkout.CodeExpiresAt)
            {
                return AppResponses.NotFound<ExchangeOfflineCodeResponse>(LinkExpired);
            }

            // A browser that already holds a device token for this lecturer keeps it; any other browser gets a new device.
            OfflineDevice? device = null;

            if (!string.IsNullOrWhiteSpace(request.Request.DeviceToken))
            {
                device = await unit.OfflineDevices.LoadByTokenHashAsync(OfflineSecrets.Hash(request.Request.DeviceToken.Trim()), cancellationToken)
                    .ConfigureAwait(false);

                if (device is not null && !device.BelongsTo(checkout.UserId))
                {
                    device = null;
                }
            }

            string? token = null;

            if (device is null)
            {
                token = OfflineSecrets.Create();
                device = OfflineDevice.Register(checkout.UserId, checkout.DeviceLabel, OfflineSecrets.Hash(token), now);
                await unit.OfflineDevices.CreateAsync(device, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                device.Seen(now);
            }

            // The wipe report key is given once per device, like the token; a device from before wipe reports gets one now.
            string? wipeKey = null;

            if (!device.HasWipeKey)
            {
                wipeKey = OfflineSecrets.Create();
                device.SetWipeKey(OfflineSecrets.Hash(wipeKey));
            }

            checkout.Collect(device.Id, codeHash, now);

            // Two exchanges of one code race on the checkout's row version; the loser is refused as a conflict.
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(new ExchangeOfflineCodeResponse(device.Id, token, checkout.Id, checkout.BatchReviewId, checkout.ExpiresAt,
                wipeKey));
        });
    }

    public async Task<AppResponse<OfflineDeviceIdentity>> Handle(FindOfflineDeviceQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return AppResponses.NotFound<OfflineDeviceIdentity>("Device not found.");
        }

        var hash = OfflineSecrets.Hash(request.Token.Trim());
        var device = await unit.OfflineDevices.FirstOrDefaultAsync(query => query.Where(item => item.TokenHash == hash)
            .Select(item => new OfflineDeviceIdentity(item.Id, item.UserId)), cancellationToken).ConfigureAwait(false);

        return device is null ? AppResponses.NotFound<OfflineDeviceIdentity>("Device not found.") : AppResponses.Success(device);
    }

    public Task<AppResponse<OfflineWipeReportResponse>> Handle(ReportOfflineWipeCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            // The workspace filter applies: a key from another workspace finds nothing here.
            var device = await unit.OfflineDevices.LoadByWipeKeyHashAsync(OfflineSecrets.Hash(request.Request.WipeKey.Trim()), cancellationToken)
                .ConfigureAwait(false);

            if (device is null)
            {
                return AppResponses.NotFound<OfflineWipeReportResponse>(UnknownWipeKey);
            }

            var now = clock.GetUtcNow();

            // Everything on the device went, so every copy it held ends. A copy that already ended only has its wipe confirmed.
            var checkouts = await unit.OfflineCheckouts.LoadAsync(checkout => checkout.DeviceId == device.Id && checkout.WipedAt == null, cancellationToken)
                .ConfigureAwait(false);

            var ended = 0;

            foreach (var checkout in checkouts)
            {
                var wasLive = checkout.CanSync;

                if (!checkout.RecordWipedOnDevice(OfflineMarking.WipedAfterWrongPins, now))
                {
                    continue;
                }

                ended += wasLive ? 1 : 0;
                await unit.OfflineAudit.CreateAsync(OfflineAuditEntry.For(OfflineAuditKind.Wiped, checkout, device.UserId, OfflineMarking.WipedAfterWrongPins,
                    now), cancellationToken).ConfigureAwait(false);
            }

            if (checkouts.Count > 0)
            {
                await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            }

            return AppResponses.Success(new OfflineWipeReportResponse(device.Id, ended));
        });
    }
}
