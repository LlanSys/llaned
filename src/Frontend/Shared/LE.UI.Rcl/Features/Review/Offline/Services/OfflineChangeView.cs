namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>A change in conflict or refused, for the lecturer to settle: what they did beside what the server has now.</summary>
public sealed record OfflineChangeView(
    Guid CheckoutId,
    string Key,
    Guid ScriptId,
    string Student,
    string What,
    string State,
    string? Message,
    string Mine,
    string? Theirs);
