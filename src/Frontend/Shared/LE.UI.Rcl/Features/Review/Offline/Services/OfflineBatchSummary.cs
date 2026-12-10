namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>
/// One batch on this device as listed in the offline app. State is Active, Expired (locked, sync only) or Revoked (being
/// wiped). Unsynced counts changes not yet accepted, including conflicts and refusals.
/// </summary>
public sealed record OfflineBatchSummary(
    Guid CheckoutId,
    Guid BatchReviewId,
    string CourseCode,
    string ExamTitle,
    string State,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastSyncAt,
    int Scripts,
    int Approved,
    int Unsynced,
    int Conflicts,
    int Refused,
    int MissingPages,
    bool IsDownloaded,
    string? Reason);
