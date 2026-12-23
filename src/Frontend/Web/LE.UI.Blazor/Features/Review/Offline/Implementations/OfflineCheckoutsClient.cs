using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Review.Offline.Implementations;

/// <summary>Offline copies and the block list through the Review offline API, with the signed-in session.</summary>
internal sealed class OfflineCheckoutsClient(IBackendApiClient api, IAuthSession session, IOptions<BackendApiSettings> settings)
    : IOfflineCheckoutsClient
{
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Review.Root, settings.Value.Version).TrimEnd('/') + "/offline";

    public Task<AppResponse<TakeOfflineResponse>> TakeOfflineAsync(TakeOfflineRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<TakeOfflineResponse>(HttpMethod.Post, _root + "/checkouts", request, cancellationToken: ct);
    }

    public Task<AppResponse<AcademicPage<OfflineCheckoutResponse>>> GetCheckoutsAsync(Guid? batchId, bool current, bool mine, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("batchId", batchId?.ToString("D")), ("current", current ? "true" : "false"),
            ("mine", mine ? "true" : null));
        return api.SendAsync<AcademicPage<OfflineCheckoutResponse>>(HttpMethod.Get, _root + "/checkouts" + query, cancellationToken: ct);
    }

    public Task<AppResponse<OfflineCheckoutResponse>> RevokeAsync(Guid checkoutId, string? reason, CancellationToken ct = default)
    {
        return api.SendAsync<OfflineCheckoutResponse>(HttpMethod.Post, $"{_root}/checkouts/{checkoutId:D}/revoke", new RevokeOfflineRequest { Reason = reason },
            cancellationToken: ct);
    }

    public Task<AppResponse<IReadOnlyList<OfflineBlockResponse>>> GetBlocksAsync(CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<OfflineBlockResponse>>(HttpMethod.Get, _root + "/blocks", cancellationToken: ct);
    }

    public Task<AppResponse<OfflineBlockResponse>> BlockAsync(OfflineBlockRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<OfflineBlockResponse>(HttpMethod.Post, _root + "/blocks", request, cancellationToken: ct);
    }

    public Task<AppResponse<bool>> UnblockAsync(string userId, CancellationToken ct = default)
    {
        return api.SendAsync<bool>(HttpMethod.Delete, $"{_root}/blocks/{Uri.EscapeDataString(userId)}", cancellationToken: ct);
    }

    public Task<Guid?> GetWorkspaceIdAsync(CancellationToken ct = default)
    {
        return Task.FromResult(session.CurrentUser?.TenantId);
    }

    public Task<string?> GetUserIdAsync(CancellationToken ct = default)
    {
        return Task.FromResult(session.CurrentUser?.AppUserId);
    }
}
