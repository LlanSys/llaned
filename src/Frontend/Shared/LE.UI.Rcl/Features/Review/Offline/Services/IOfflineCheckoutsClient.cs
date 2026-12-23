using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Review.Offline.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>Offline copies from the online Review pages, with the signed-in session. The web host supplies the adapter.</summary>
public interface IOfflineCheckoutsClient
{
    /// <summary>Takes a batch offline and returns the one-time code the offline app exchanges within a minute.</summary>
    Task<AppResponse<TakeOfflineResponse>> TakeOfflineAsync(TakeOfflineRequest request, CancellationToken ct = default);

    /// <summary>The user's own copies; everyone's for <c>review.manage-all</c>. Current leaves out ended copies.</summary>
    Task<AppResponse<AcademicPage<OfflineCheckoutResponse>>> GetCheckoutsAsync(Guid? batchId, bool current, bool mine, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<OfflineCheckoutResponse>> RevokeAsync(Guid checkoutId, string? reason, CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<OfflineBlockResponse>>> GetBlocksAsync(CancellationToken ct = default);

    Task<AppResponse<OfflineBlockResponse>> BlockAsync(OfflineBlockRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> UnblockAsync(string userId, CancellationToken ct = default);

    /// <summary>The workspace the signed-in session belongs to, which the offline app needs to reach the API.</summary>
    Task<Guid?> GetWorkspaceIdAsync(CancellationToken ct = default);

    /// <summary>The signed-in user's id, to tell their own copies from others'.</summary>
    Task<string?> GetUserIdAsync(CancellationToken ct = default);
}
