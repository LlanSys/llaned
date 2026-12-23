using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.Features.Review;

/// <summary>
/// Offline marking: a device token stands in for the lecturer only on the offline endpoints, every call rechecks live
/// access, and queued changes go through the same review rules as the online page.
/// </summary>
public sealed partial class ReviewApiTests
{
    private const string Offline = "/offline";
    private const string Settings = "/api/v1/shared/tenant-settings";

    [Fact]
    public async Task OfflineCopiesSyncThroughTheReviewRules()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "CAT 1", "Compare stacks and queues.", scripts: 2);
        await GradeAllAsync(tenant);
        var marker = await AssistantAsync(tenant, offeringId);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var offline = Client(tenant, marker, Lecturer);
        var batch = await BatchAsync(lead, batchId);
        var reviewId = batch.Summary.Id;

        // Off until the institution turns it on; then the notice comes before the first download.
        await AssertStatusAsync(HttpStatusCode.Forbidden, offline, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: true));
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, offline, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: false));
        var taken = await SendAsync<TakeOfflineResponse>(offline, HttpMethod.Post, Offline + "/checkouts", Take(batchId, notice: true));
        Assert.Equal(reviewId, taken.BatchReviewId);

        // One device at a time holds the batch, and the one-time code works once. A new device gets a wipe report key.
        await AssertStatusAsync(HttpStatusCode.Conflict, offline, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: false));
        var exchanged = await ExchangeAsync(tenant, taken.Code, null);
        Assert.False(string.IsNullOrEmpty(exchanged.DeviceToken));
        Assert.False(string.IsNullOrEmpty(exchanged.WipeKey));
        Assert.NotEqual(exchanged.DeviceToken, exchanged.WipeKey);

        using (var again = Device(tenant, null))
        {
            var reused = await again.PostAsJsonAsync(Root + Offline + "/devices/exchange", new ExchangeOfflineCodeRequest { Code = taken.Code });
            Assert.Equal(HttpStatusCode.NotFound, reused.StatusCode);
        }

        // The device token opens only the offline endpoints, and those accept no session token.
        using var device = Device(tenant, exchanged.DeviceToken);
        var bundlePath = Root + Offline + $"/checkouts/{taken.CheckoutId}/bundle";
        Assert.Equal(HttpStatusCode.Unauthorized, (await device.GetAsync(Root + $"/batches/{reviewId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await offline.GetAsync(bundlePath)).StatusCode);

        using (var bearer = await BearerAsync(tenant, marker))
        {
            Assert.Equal(HttpStatusCode.OK, (await bearer.GetAsync(Root + $"/batches/{reviewId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await bearer.GetAsync(bundlePath)).StatusCode);
        }

        var bundle = await DeviceAsync<OfflineBundleResponse>(device, HttpMethod.Get, Offline + $"/checkouts/{taken.CheckoutId}/bundle", null);
        Assert.Equal(("Active", false), (bundle.Checkout.Status, bundle.Checkout.Wipe));
        Assert.Equal(reviewId, bundle.Batch!.Summary.Id);
        Assert.Equal(2, bundle.Scripts.Count);
        var first = bundle.Scripts.Single(script => script.RegistrationNumber == Students[0]);
        var second = bundle.Scripts.Single(script => script.RegistrationNumber == Students[1]);
        var image = await device.GetAsync(Root + Offline + $"/checkouts/{taken.CheckoutId}/scripts/{first.Id}/pages/1/image");
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal((1, 1), ((await BatchAsync(offline, reviewId)).OfflineCopies, (await BatchAsync(offline, reviewId)).MyOfflineCopies));
        using var otherLecturer = Client(tenant, "lead-2", Everything);
        Assert.Equal((1, 0), ((await BatchAsync(otherLecturer, reviewId)).OfflineCopies, (await BatchAsync(otherLecturer, reviewId)).MyOfflineCopies));

        // Someone changes the second script online while the device is offline.
        var online = await SaveAsync(lead, await ScriptAsync(lead, batch, Students[1]), "2", 6m, "Marked online", null);

        // Two edits made on one downloaded version both apply; a stale script conflicts; a rule failure is refused.
        var sync = await SyncAsync(device, new OfflineSyncRequest
        {
            Changes =
            [
                Mark(taken.CheckoutId, "k-1", first, 7m, "Offline"),
                Mark(taken.CheckoutId, "k-2", first, 8m, "Offline again"),
                Mark(taken.CheckoutId, "k-3", second, 5m, "Offline"),
                Mark(taken.CheckoutId, "k-4", first, 10.5m, "Too generous"),
                Mark(taken.CheckoutId, "k-5", first with { Id = Guid.CreateVersion7() }, 1m, "Not in the batch")
            ]
        });

        Assert.Equal(["Applied", "Applied", "Conflict", "Refused", "Refused"], sync.Results.Select(result => result.Outcome));
        Assert.Equal(8m, sync.Results[1].Script!.Answers.Single(answer => answer.Label == "2").FinalMark);
        Assert.Equal(online.RowVersion, sync.Results[2].ScriptRowVersion);
        Assert.Equal(6m, sync.Results[2].Script!.Answers.Single(answer => answer.Label == "2").FinalMark);
        Assert.False(string.IsNullOrEmpty(sync.Results[3].Message));
        var state = Assert.Single(sync.Checkouts);
        Assert.Equal(("Active", false), (state.Status, state.Wipe));

        // Sending the same change again does nothing; approval follows the same rules as online.
        var resent = await SyncAsync(device, new OfflineSyncRequest
        {
            Changes = [Mark(taken.CheckoutId, "k-1", first, 7m, "Offline"), Approve(taken.CheckoutId, "k-6", first)]
        });

        Assert.Equal(["AlreadyApplied", "Applied"], resent.Results.Select(result => result.Outcome));
        var marked = await ScriptAsync(lead, batch, Students[0]);
        Assert.Equal((8m, "Approved"), (marked.Answers.Single(answer => answer.Label == "2").FinalMark, marked.Status));

        // A sync renews the copy for fourteen days.
        await SetExpiryAsync(taken.CheckoutId, DateTimeOffset.UtcNow.AddDays(1));
        var renewed = Assert.Single((await SyncAsync(device, new OfflineSyncRequest { CheckoutIds = [taken.CheckoutId] })).Checkouts);
        Assert.True(renewed.ExpiresAt > DateTimeOffset.UtcNow.AddDays(13));

        // An expired copy syncs its last changes once and is then returned and wiped.
        await SetExpiryAsync(taken.CheckoutId, DateTimeOffset.UtcNow.AddMinutes(-1));
        var theirs = sync.Results[2].Script!;
        var last = await SyncAsync(device, new OfflineSyncRequest { Changes = [Mark(taken.CheckoutId, "k-7", theirs, 6m, "Agreed with the online mark", "Good comparison.")] });
        Assert.Equal("Applied", Assert.Single(last.Results).Outcome);
        Assert.Equal(("Returned", true), (last.Checkouts[0].Status, last.Checkouts[0].Wipe));
        var late = await SyncAsync(device, new OfflineSyncRequest
        {
            Changes = [Mark(taken.CheckoutId, "k-8", last.Results[0].Script!, 5m, "Too late")],
            WipedCheckoutIds = [taken.CheckoutId]
        });

        Assert.Equal("Refused", Assert.Single(late.Results).Outcome);
        Assert.Equal(0, (await BatchAsync(lead, reviewId)).OfflineCopies);
        await WithReviewsAsync(async db =>
        {
            var copy = await db.OfflineCheckouts.IgnoreQueryFilters().SingleAsync(item => item.Id == taken.CheckoutId);
            Assert.NotNull(copy.WipeSentAt);
            Assert.NotNull(copy.WipedAt);
            var kinds = await db.OfflineAuditEntries.IgnoreQueryFilters().Where(entry => entry.CheckoutId == taken.CheckoutId).Select(entry => entry.Kind).ToListAsync();
            Assert.Contains(OfflineAuditKind.Downloaded, kinds);
            Assert.Contains(OfflineAuditKind.Synced, kinds);
            Assert.Contains(OfflineAuditKind.Renewed, kinds);
            Assert.Contains(OfflineAuditKind.Returned, kinds);
            Assert.Contains(OfflineAuditKind.WipeSent, kinds);
            Assert.Contains(OfflineAuditKind.Wiped, kinds);
        });

        // The batch can be taken offline again once the copy has ended.
        var retaken = await SendAsync<TakeOfflineResponse>(offline, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: false));
        var sameDevice = await ExchangeAsync(tenant, retaken.Code, exchanged.DeviceToken);
        Assert.Equal((exchanged.DeviceId, (string?)null, (string?)null), (sameDevice.DeviceId, sameDevice.DeviceToken, sameDevice.WipeKey));
    }

    [Fact]
    public async Task OfflineAccessEndsTheMomentTheLecturerMayNoLongerMark()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "CAT 2", "Explain recursion.", scripts: 2);
        await GradeAllAsync(tenant);
        var marker = await AssistantAsync(tenant, offeringId);
        var leaver = await AssistantAsync(tenant, offeringId);
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var markerClient = Client(tenant, marker, Lecturer);
        using var assistant = Client(tenant, leaver, Lecturer);
        using var admin = Client(tenant, "review-admin", Everything);
        var reviewId = (await BatchAsync(lead, batchId)).Summary.Id;

        var (markerCopy, markerToken) = await TakeOfflineAsync(tenant, markerClient, reviewId, null);
        var (assistantCopy, assistantToken) = await TakeOfflineAsync(tenant, assistant, reviewId, null);
        using var markerDevice = Device(tenant, markerToken);
        using var assistantDevice = Device(tenant, assistantToken);
        Assert.Equal(2, (await BatchAsync(markerClient, reviewId)).OfflineCopies);

        // A device cannot use another lecturer's copy.
        Assert.Equal(HttpStatusCode.NotFound, (await assistantDevice.GetAsync(Root + Offline + $"/checkouts/{markerCopy}/bundle")).StatusCode);
        var bundle = await DeviceAsync<OfflineBundleResponse>(markerDevice, HttpMethod.Get, Offline + $"/checkouts/{markerCopy}/bundle", null);
        var foreign = await SyncAsync(assistantDevice, new OfflineSyncRequest { Changes = [Mark(markerCopy, "x-1", bundle.Scripts[0], 1m, "Not mine")] });
        Assert.Equal("Refused", Assert.Single(foreign.Results).Outcome);

        // Copies are listed for their lecturer, everyone's for review.manage-all, and can be revoked from the Review page.
        Assert.Single((await SendAsync<AcademicPage<OfflineCheckoutResponse>>(markerClient, HttpMethod.Get, Offline + "/checkouts?current=true", null)).Items);
        Assert.Equal(2, (await SendAsync<AcademicPage<OfflineCheckoutResponse>>(admin, HttpMethod.Get, Offline + $"/checkouts?batchId={batchId}", null)).TotalRecords);
        await AssertStatusAsync(HttpStatusCode.NotFound, markerClient, HttpMethod.Post, Offline + $"/checkouts/{assistantCopy}/revoke", new RevokeOfflineRequest());
        await SendAsync<OfflineCheckoutResponse>(markerClient, HttpMethod.Post, Offline + $"/checkouts/{markerCopy}/revoke", new RevokeOfflineRequest());
        var revoked = await DeviceAsync<OfflineBundleResponse>(markerDevice, HttpMethod.Get, Offline + $"/checkouts/{markerCopy}/bundle", null);
        Assert.Equal(("Revoked", true, true), (revoked.Checkout.Status, revoked.Checkout.Wipe, revoked.Batch is null));

        // Blocked by an administrator: the copy ends at once and no new one can be taken.
        (markerCopy, _) = await TakeOfflineAsync(tenant, markerClient, reviewId, markerToken);
        await SendAsync<OfflineBlockResponse>(admin, HttpMethod.Post, Offline + "/blocks", new OfflineBlockRequest { UserId = marker, Reason = "Lost laptop" });
        await AssertEndedAsync(markerDevice, markerCopy, "not allowed to mark offline");
        await AssertStatusAsync(HttpStatusCode.Forbidden, markerClient, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: false));
        Assert.Single(await SendAsync<IReadOnlyList<OfflineBlockResponse>>(admin, HttpMethod.Get, Offline + "/blocks", null));
        await AssertStatusAsync(HttpStatusCode.Forbidden, markerClient, HttpMethod.Get, Offline + "/blocks", null);
        await SendAsync<bool>(admin, HttpMethod.Delete, Offline + $"/blocks/{marker}", null);

        // The institution turns offline marking off.
        (markerCopy, _) = await TakeOfflineAsync(tenant, markerClient, reviewId, markerToken);
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOff);
        await AssertEndedAsync(markerDevice, markerCopy, "turned off");
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);

        // The lecturer loses review.mark.
        (markerCopy, _) = await TakeOfflineAsync(tenant, markerClient, reviewId, markerToken);
        await WithAccountAsync(tenant, marker, (users, user) => users.RemoveClaimAsync(user, new Claim("permission", ReviewAccess.Mark)));
        await AssertEndedAsync(markerDevice, markerCopy, "no longer have permission");
        await WithAccountAsync(tenant, marker, (users, user) => users.AddClaimAsync(user, new Claim("permission", ReviewAccess.Mark)));

        // The account is deactivated.
        (markerCopy, _) = await TakeOfflineAsync(tenant, markerClient, reviewId, markerToken);
        await WithAccountAsync(tenant, marker, (users, user) =>
        {
            user.IsActive = false;
            return users.UpdateAsync(user);
        });

        await AssertEndedAsync(markerDevice, markerCopy, "no longer active");
        await WithAccountAsync(tenant, marker, (users, user) =>
        {
            user.IsActive = true;
            return users.UpdateAsync(user);
        });

        // The assistant leaves the course.
        using (var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions)))
        {
            var removed = await registry.DeleteAsync($"/api/v1/academic-registry/offerings/{offeringId}/lecturers/{leaver}");
            Assert.True(removed.IsSuccessStatusCode, await removed.Content.ReadAsStringAsync());
        }

        await AssertEndedAsync(assistantDevice, assistantCopy, "no longer the lead or assistant");

        // The batch is submitted for moderation.
        (markerCopy, _) = await TakeOfflineAsync(tenant, markerClient, reviewId, markerToken);
        var batch = await BatchAsync(lead, reviewId);

        foreach (var item in batch.Scripts)
        {
            var script = await SendAsync<ReviewScriptDetailResponse>(lead, HttpMethod.Get, $"/scripts/{item.Id}", null);

            if (script.Status != "Approved")
            {
                await ScriptActionAsync(lead, script, "approve");
            }
        }

        await BatchActionAsync(lead, await BatchAsync(lead, reviewId), "submit");
        await AssertEndedAsync(markerDevice, markerCopy, "submitted or is final");
        Assert.Equal(0, (await BatchAsync(lead, reviewId)).OfflineCopies);
    }

    private static TakeOfflineRequest Take(Guid batchId, bool notice)
    {
        return new TakeOfflineRequest { BatchId = batchId, DeviceLabel = "Laptop", NoticeAccepted = notice };
    }

    private static OfflineChangeRequest Mark(Guid checkoutId, string key, ReviewScriptDetailResponse script, decimal mark, string reason, string? comment = null)
    {
        return new OfflineChangeRequest
        {
            CheckoutId = checkoutId,
            IdempotencyKey = key,
            Kind = OfflineMarking.SaveAnswer,
            ScriptId = script.Id,
            ScriptRowVersion = script.RowVersion,
            AnswerId = script.Answers.Single(answer => answer.Label == "2").Id,
            Mark = mark,
            InternalReason = reason,
            StudentComment = comment
        };
    }

    private static OfflineChangeRequest Approve(Guid checkoutId, string key, ReviewScriptDetailResponse script)
    {
        return new OfflineChangeRequest
        {
            CheckoutId = checkoutId,
            IdempotencyKey = key,
            Kind = OfflineMarking.ApproveScript,
            ScriptId = script.Id,
            ScriptRowVersion = script.RowVersion
        };
    }

    private async Task<(Guid CheckoutId, string DeviceToken)> TakeOfflineAsync(Guid tenant, HttpClient lecturer, Guid reviewId, string? deviceToken)
    {
        var taken = await SendAsync<TakeOfflineResponse>(lecturer, HttpMethod.Post, Offline + "/checkouts", Take(reviewId, notice: true));
        var exchanged = await ExchangeAsync(tenant, taken.Code, deviceToken);
        return (taken.CheckoutId, exchanged.DeviceToken ?? deviceToken!);
    }

    private async Task<ExchangeOfflineCodeResponse> ExchangeAsync(Guid tenant, string code, string? deviceToken)
    {
        using var anonymous = Device(tenant, null);
        return await DeviceAsync<ExchangeOfflineCodeResponse>(anonymous, HttpMethod.Post, Offline + "/devices/exchange",
            new ExchangeOfflineCodeRequest { Code = code, DeviceToken = deviceToken });
    }

    private static Task<OfflineSyncResponse> SyncAsync(HttpClient device, OfflineSyncRequest request)
    {
        return DeviceAsync<OfflineSyncResponse>(device, HttpMethod.Post, Offline + "/sync", request);
    }

    /// <summary>The device's next sync revokes the copy, says why and asks for a wipe.</summary>
    private static async Task AssertEndedAsync(HttpClient device, Guid checkoutId, string reason)
    {
        var state = Assert.Single((await SyncAsync(device, new OfflineSyncRequest { CheckoutIds = [checkoutId] })).Checkouts, item => item.CheckoutId == checkoutId);
        Assert.Equal(("Revoked", true), (state.Status, state.Wipe));
        Assert.Contains(reason, state.Reason, StringComparison.OrdinalIgnoreCase);
    }

    private static Task<T> DeviceAsync<T>(HttpClient device, HttpMethod method, string path, object? body)
    {
        return SendToAsync<T>(device, method, Root + path, body);
    }

    private HttpClient Device(Guid tenant, string? token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());

        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(OfflineMarking.DeviceScheme, token);
        }

        return client;
    }

    private async Task SetExpiryAsync(Guid checkoutId, DateTimeOffset expiresAt)
    {
        await WithReviewsAsync(db => db.OfflineCheckouts.IgnoreQueryFilters().Where(item => item.Id == checkoutId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ExpiresAt, expiresAt)));
    }

    private async Task SetOfflineMarkingAsync(Guid tenant, string value)
    {
        using var settings = Client(tenant, "settings-admin", "tenant-settings.view,tenant-settings.update");
        var catalogue = await SendToAsync<IReadOnlyList<CatalogOrgSettingResponse>>(settings, HttpMethod.Get, Settings + "/catalogue", null);
        var current = catalogue.Single(setting => setting.Definition.Key == OfflineMarking.SettingKey);
        var saved = await settings.PutAsJsonAsync(Settings + "/catalogue/" + OfflineMarking.SettingKey, new SaveCatalogOrgSettingRequest(value, current.Revision));
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
    }

    /// <summary>A new assistant lecturer on the offering, with a real account. Account ids are global, so each test makes its own.</summary>
    private async Task<string> AssistantAsync(Guid tenant, Guid offeringId)
    {
        var userId = $"marker-{Guid.CreateVersion7():N}";
        await CreateAccountAsync(tenant, userId);
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{offeringId}/lecturers",
            new AssignLecturerRequest { UserId = userId, Role = "Assistant" });

        return userId;
    }

    /// <summary>A real account for a lecturer, so device calls read its live state; review permissions are direct grants.</summary>
    private async Task CreateAccountAsync(Guid tenant, string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, tenant, userId, $"{userId}@example.test", "test");
        user.Id = userId;
        user.IsActive = true;
        user.EmailConfirmed = true;
        Assert.True((await users.CreateAsync(user)).Succeeded);

        foreach (var permission in new[] { ReviewAccess.View, ReviewAccess.Mark })
        {
            Assert.True((await users.AddClaimAsync(user, new Claim("permission", permission))).Succeeded);
        }
    }

    private async Task WithAccountAsync(Guid tenant, string userId, Func<UserManager<AppUser>, AppUser, Task<IdentityResult>> change)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByIdAsync(userId) ?? throw new InvalidOperationException(userId);
        Assert.True((await change(users, user)).Succeeded);
    }

    /// <summary>A signed-in bearer session for the account, as the web app holds.</summary>
    private async Task<HttpClient> BearerAsync(Guid tenant, string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        services.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var user = await services.GetRequiredService<UserManager<AppUser>>().FindByIdAsync(userId) ?? throw new InvalidOperationException(userId);
        var session = await services.GetRequiredService<ISessionService>().CreateSessionAsync(user.Id, Guid.CreateVersion7(), "127.0.0.1", "integration");
        Assert.True(session.IsSuccess);
        var claims = await services.GetRequiredService<IClaimsService>().GetUserClaimsAsync(user, session.Data);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await services.GetRequiredService<IJwtService>().CreateTokenAsync(claims));
        return client;
    }
}
