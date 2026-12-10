using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// A batch for marking offline: the batch as the online page shows it and every script with its answers, marks and row
/// version. Batch is null and Scripts empty when the copy can no longer be downloaded; Checkout says why.
/// </summary>
public sealed record OfflineBundleResponse(
    OfflineCheckoutStateResponse Checkout,
    ReviewBatchDetailResponse? Batch,
    IReadOnlyList<ReviewScriptDetailResponse> Scripts);
