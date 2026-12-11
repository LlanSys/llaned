namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// An offline copy as listed online: whose, which batch, which device, and its state. Source, SittingDate and DueAt tell
/// copies of the same exam apart, as the Review list does.
/// </summary>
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
    string? Reason,
    string? Source = null,
    DateOnly? SittingDate = null,
    DateTimeOffset? DueAt = null);
