using System.Net;
using System.Net.Http.Json;
using LE.Domain.Features.Review.Offline.Enums;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LE.Tests.Integration.Features.Review;

/// <summary>
/// Getting a batch back after losing the device that held it: the wipe report a device sends after five wrong PINs
/// deleted its store, and a lecturer replacing their own unreachable copy from the Take Offline dialog.
/// </summary>
public sealed partial class ReviewApiTests
{
    private const string Wipes = Offline + "/wipes";

    [Fact]
    public async Task AWipeReportEndsOnlyThatDevicesCopies()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "CAT 3", "Explain hashing.", scripts: 2);
        await GradeAllAsync(tenant);
        var marker = await AssistantAsync(tenant, offeringId);
        var colleague = await AssistantAsync(tenant, offeringId);
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);
        using var markerClient = Client(tenant, marker, Lecturer);
        using var colleagueClient = Client(tenant, colleague, Lecturer);
        var reviewId = (await BatchAsync(markerClient, batchId)).Summary.Id;

        var markerTaken = await SendAsync<TakeOfflineResponse>(markerClient, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: true));
        var markerDevice = await ExchangeAsync(tenant, markerTaken.Code, null);
        var colleagueTaken = await SendAsync<TakeOfflineResponse>(colleagueClient, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: true));
        var colleagueDevice = await ExchangeAsync(tenant, colleagueTaken.Code, null);
        var wipeKey = markerDevice.WipeKey!;

        // The key is no device token: it reads and syncs nothing.
        using (var withKey = Device(tenant, wipeKey))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await withKey.GetAsync(Root + Offline + $"/checkouts/{markerTaken.CheckoutId}/bundle")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await withKey.PostAsJsonAsync(Root + Offline + "/sync", new OfflineSyncRequest())).StatusCode);
        }

        // An unknown key, a device token in its place, or the key in another workspace end nothing.
        var otherTenant = await RegisterAsync();
        Assert.Equal(HttpStatusCode.NotFound, await ReportWipeAsync(tenant, "not-a-key"));
        Assert.Equal(HttpStatusCode.NotFound, await ReportWipeAsync(tenant, markerDevice.DeviceToken!));
        Assert.Equal(HttpStatusCode.NotFound, await ReportWipeAsync(otherTenant, wipeKey));
        Assert.Equal(HttpStatusCode.BadRequest, await ReportWipeAsync(tenant, string.Empty));
        Assert.Equal(HttpStatusCode.Conflict, await TakeStatusAsync(markerClient, Take(reviewId, notice: false)));

        // The device's own key ends its copy, records the wipe and frees the batch.
        using (var anonymous = Device(tenant, null))
        {
            var report = await DeviceAsync<OfflineWipeReportResponse>(anonymous, HttpMethod.Post, Wipes, new OfflineWipeReportRequest { WipeKey = wipeKey });
            Assert.Equal((markerDevice.DeviceId, 1), (report.DeviceId, report.Ended));

            // Idempotent: the browser may send it again if the answer was lost.
            var again = await DeviceAsync<OfflineWipeReportResponse>(anonymous, HttpMethod.Post, Wipes, new OfflineWipeReportRequest { WipeKey = wipeKey });
            Assert.Equal((markerDevice.DeviceId, 0), (again.DeviceId, again.Ended));
        }

        await WithReviewsAsync(async db =>
        {
            var ended = await db.OfflineCheckouts.IgnoreQueryFilters().SingleAsync(item => item.Id == markerTaken.CheckoutId);
            Assert.Equal((OfflineCheckoutStatus.Revoked, OfflineMarking.WipedAfterWrongPins), (ended.Status, ended.Reason));
            Assert.NotNull(ended.WipedAt);

            var entry = await db.OfflineAuditEntries.IgnoreQueryFilters()
                .SingleAsync(item => item.CheckoutId == markerTaken.CheckoutId && item.Kind == OfflineAuditKind.Wiped);

            Assert.Equal((OfflineMarking.WipedAfterWrongPins, marker, marker), (entry.Detail, entry.ActorId, entry.UserId));
            Assert.Equal(markerDevice.DeviceId, entry.DeviceId);

            // Another lecturer's device on the same batch is untouched.
            var other = await db.OfflineCheckouts.IgnoreQueryFilters().SingleAsync(item => item.Id == colleagueTaken.CheckoutId);
            Assert.Equal((OfflineCheckoutStatus.Active, (DateTimeOffset?)null), (other.Status, other.WipedAt));
        });

        // A stolen device token finds the copy ended; the colleague's device still syncs.
        using (var stolen = Device(tenant, markerDevice.DeviceToken))
        {
            await AssertEndedAsync(stolen, markerTaken.CheckoutId, "5 wrong PINs");
        }

        using (var colleagueBrowser = Device(tenant, colleagueDevice.DeviceToken))
        {
            var state = Assert.Single((await SyncAsync(colleagueBrowser, new OfflineSyncRequest { CheckoutIds = [colleagueTaken.CheckoutId] })).Checkouts);
            Assert.Equal(("Active", false), (state.Status, state.Wipe));
        }

        // The lecturer takes the batch offline again, on a new device.
        var retaken = await SendAsync<TakeOfflineResponse>(markerClient, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: false));
        var newDevice = await ExchangeAsync(tenant, retaken.Code, null);
        Assert.NotEqual(markerDevice.DeviceId, newDevice.DeviceId);
        Assert.NotEqual(wipeKey, newDevice.WipeKey);
    }

    [Fact]
    public async Task ALecturerCanEndTheirOwnUnreachableCopyAndTakeTheBatchHere()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "CAT 4", "Explain sorting.", scripts: 2);
        await GradeAllAsync(tenant);
        var marker = await AssistantAsync(tenant, offeringId);
        var colleague = await AssistantAsync(tenant, offeringId);
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);
        using var markerClient = Client(tenant, marker, Lecturer);
        using var colleagueClient = Client(tenant, colleague, Lecturer);
        var reviewId = (await BatchAsync(markerClient, batchId)).Summary.Id;

        var (lostCopy, lostToken) = await TakeOfflineAsync(tenant, markerClient, reviewId, null);
        var (colleagueCopy, _) = await TakeOfflineAsync(tenant, colleagueClient, reviewId, null);

        // Without the replace option the lecturer's own active copy is in the way, and says so.
        var refused = await markerClient.PostAsJsonAsync(Root + Offline + "/checkouts", Take(reviewId, notice: false));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains(OfflineMarking.HeldElsewhere, await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // With it, the old copy ends and the new one is issued in one step.
        var replace = Take(reviewId, notice: false);
        replace.ReplaceOwnCopy = true;
        var taken = await SendAsync<TakeOfflineResponse>(markerClient, HttpMethod.Post, Offline + "/checkouts", replace);
        Assert.NotEqual(lostCopy, taken.CheckoutId);

        await WithReviewsAsync(async db =>
        {
            var ended = await db.OfflineCheckouts.IgnoreQueryFilters().SingleAsync(item => item.Id == lostCopy);
            Assert.Equal((OfflineCheckoutStatus.Revoked, OfflineMarking.ReplacedByNewCopy), (ended.Status, ended.Reason));
            var entry = await db.OfflineAuditEntries.IgnoreQueryFilters().SingleAsync(item => item.CheckoutId == lostCopy && item.Kind == OfflineAuditKind.Revoked);
            Assert.Equal((marker, OfflineMarking.ReplacedByNewCopy), (entry.ActorId, entry.Detail));

            // Only the lecturer's own copy ends.
            var other = await db.OfflineCheckouts.IgnoreQueryFilters().SingleAsync(item => item.Id == colleagueCopy);
            Assert.Equal(OfflineCheckoutStatus.Active, other.Status);
        });

        // If the old device ever connects, it is told to wipe; the new copy works on the new device.
        using (var oldDevice = Device(tenant, lostToken))
        {
            await AssertEndedAsync(oldDevice, lostCopy, "another device");
        }

        var exchanged = await ExchangeAsync(tenant, taken.Code, null);
        using var newDevice = Device(tenant, exchanged.DeviceToken);
        var bundle = await DeviceAsync<OfflineBundleResponse>(newDevice, HttpMethod.Get, Offline + $"/checkouts/{taken.CheckoutId}/bundle", null);
        Assert.Equal(("Active", reviewId), (bundle.Checkout.Status, bundle.Batch!.Summary.Id));

        // Replacing works only on the lecturer's own copies: the colleague's copy never blocked them, and theirs still blocks them.
        Assert.Equal(HttpStatusCode.Conflict, await TakeStatusAsync(colleagueClient, Take(reviewId, notice: false)));
    }

    private async Task<HttpStatusCode> ReportWipeAsync(Guid tenant, string wipeKey)
    {
        using var anonymous = Device(tenant, null);
        using var response = await anonymous.PostAsJsonAsync(Root + Wipes, new OfflineWipeReportRequest { WipeKey = wipeKey });
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> TakeStatusAsync(HttpClient lecturer, TakeOfflineRequest request)
    {
        using var response = await lecturer.PostAsJsonAsync(Root + Offline + "/checkouts", request);
        return response.StatusCode;
    }
}
