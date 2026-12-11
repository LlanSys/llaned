namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>An offline copy as listed online: whose, which batch, which device, and its state.</summary>
public sealed record OfflineCheckoutResponse(
    Guid Id,
    Guid BatchReviewId,
    Guid BatchId,
    string ExamTitle,
    string CourseCode,
    string UserId,
    string DeviceLabel,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastSyncAt,
    string Status,
    string? Reason);
