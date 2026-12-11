namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>One result per change, in the order sent, and what to do with each copy on the device.</summary>
public sealed record OfflineSyncResponse(IReadOnlyList<OfflineChangeResultResponse> Results, IReadOnlyList<OfflineCheckoutStateResponse> Checkouts);
