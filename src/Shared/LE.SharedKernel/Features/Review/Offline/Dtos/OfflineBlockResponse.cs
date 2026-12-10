namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>A lecturer blocked from offline marking.</summary>
public sealed record OfflineBlockResponse(string UserId, string BlockedBy, DateTimeOffset BlockedAt, string? Reason);
