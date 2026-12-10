namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>
/// The offline marking app on this device: the PIN-protected store, taking a batch, syncing and returning. The
/// WebAssembly host supplies it; the online host does not.
/// </summary>
public interface IOfflineMarking
{
    /// <summary>Raised when the connection, the lock or the copies change.</summary>
    event Action? Changed;

    bool IsOnline
    {
        get;
    }

    bool IsUnlocked
    {
        get;
    }

    bool IsSyncing
    {
        get;
    }

    /// <summary>Starts watching the connection and asks the service worker to keep the app. Safe to call more than once.</summary>
    Task StartAsync();

    Task<OfflineDeviceStatus> GetStatusAsync();

    /// <summary>Sets the PIN on a device that has none and opens the store.</summary>
    Task<OfflineOutcome> SetPinAsync(string pin);

    Task<OfflineUnlockResult> UnlockAsync(string pin);

    /// <summary>Exchanges the one-time code from the online page for this device. Uses this browser's device token when it has one.</summary>
    Task<(OfflineExchange? Exchange, string? Error)> ExchangeAsync(string code, Guid workspaceId);

    /// <summary>Keeps the copy the code gave (and its device token) in the store, before anything is downloaded.</summary>
    Task<OfflineOutcome> AddAsync(OfflineExchange exchange);

    /// <summary>Downloads the batch and its page images into the store, after checking there is room.</summary>
    Task<OfflineOutcome> DownloadAsync(Guid checkoutId, IProgress<OfflineDownloadProgress>? progress, CancellationToken ct);

    Task<IReadOnlyList<OfflineBatchSummary>> GetBatchesAsync();

    Task<OfflineBatchSummary?> GetBatchAsync(Guid batchReviewId);

    Task<OfflineBatchSummary?> GetBatchForScriptAsync(Guid scriptId);

    /// <summary>Changes in conflict or refused for a batch, to settle.</summary>
    Task<IReadOnlyList<OfflineChangeView>> GetChangesToSettleAsync(Guid batchReviewId);

    /// <summary>Sends every change, takes the results and each copy's state, wipes what must go and fetches missing pages.</summary>
    Task<OfflineSyncReport> SyncAsync();

    /// <summary>Syncs, tells the server the lecturer is finished with the copy, and removes it from the device.</summary>
    Task<OfflineOutcome> ReturnAsync(Guid checkoutId);

    /// <summary>Keep Mine sends the change again on the server's version; Use Theirs drops it.</summary>
    Task ResolveAsync(Guid checkoutId, string key, bool keepMine);

    /// <summary>Removes a refused change.</summary>
    Task DismissAsync(Guid checkoutId, string key);

    Task<OfflineStorageInfo> GetStorageAsync();
}
