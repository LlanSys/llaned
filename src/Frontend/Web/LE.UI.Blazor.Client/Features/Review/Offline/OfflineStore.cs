using System.Text.Json;
using LE.UI.Rcl.Features.Review.Offline.Model;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.JSInterop;

namespace LE.UI.Blazor.Client.Features.Review.Offline;

/// <summary>
/// The encrypted IndexedDB store (wwwroot/marking-store.js). Values are JSON or bytes; the module encrypts them with the
/// key from the PIN, which it keeps in memory only.
/// </summary>
internal sealed class OfflineStore(IJSRuntime js) : IAsyncDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private Task<IJSObjectReference>? _module;

    public async Task<OfflineDeviceStatus> StatusAsync()
    {
        var status = await CallAsync<StoreStatus>("status").ConfigureAwait(false);
        return new OfflineDeviceStatus(status.HasPin, status.Unlocked, status.FailedAttempts, status.MaxAttempts);
    }

    public Task SetPinAsync(string pin)
    {
        return CallVoidAsync("setPin", pin);
    }

    public async Task<OfflineUnlockResult> UnlockAsync(string pin)
    {
        var result = await CallAsync<UnlockResult>("unlock", pin).ConfigureAwait(false);
        return new OfflineUnlockResult(result.Unlocked, result.Wiped, result.AttemptsLeft);
    }

    public async Task<T?> GetAsync<T>(string name)
    {
        var text = await CallAsync<string?>("get", name).ConfigureAwait(false);
        return text is null ? default : JsonSerializer.Deserialize<T>(text, Json);
    }

    public Task PutAsync<T>(string name, T value)
    {
        return CallVoidAsync("put", name, JsonSerializer.Serialize(value, Json));
    }

    public Task<byte[]?> GetBytesAsync(string name)
    {
        return CallAsync<byte[]?>("getBytes", name);
    }

    public Task PutBytesAsync(string name, byte[] bytes)
    {
        return CallVoidAsync("putBytes", name, bytes);
    }

    public Task<string[]> KeysAsync(string prefix)
    {
        return CallAsync<string[]>("keys", prefix);
    }

    public Task RemoveAsync(string prefix)
    {
        return CallVoidAsync("remove", prefix);
    }

    /// <summary>Deletes everything on this device, the PIN included. Wipe reports not yet sent are kept.</summary>
    public Task WipeAsync()
    {
        return CallVoidAsync("wipe", false);
    }

    /// <summary>Keeps the device's wipe report key in clear, so a wrong-PIN wipe cannot take it.</summary>
    public Task KeepWipeKeyAsync(OfflineWipeKey wipeKey)
    {
        ArgumentNullException.ThrowIfNull(wipeKey);
        return CallVoidAsync("keepWipeKey", wipeKey.DeviceId.ToString("D"), wipeKey.TenantId.ToString("D"), wipeKey.Key);
    }

    /// <summary>The wipe reports a wrong-PIN wipe left to send.</summary>
    public async Task<IReadOnlyList<OfflineWipeKey>> PendingWipeReportsAsync()
    {
        var pending = await CallAsync<StoredWipeKey[]?>("pendingWipeReports").ConfigureAwait(false) ?? [];
        return pending.Where(item => Guid.TryParse(item.DeviceId, out _) && Guid.TryParse(item.TenantId, out _) && !string.IsNullOrEmpty(item.Key))
            .Select(item => new OfflineWipeKey(Guid.Parse(item.DeviceId), Guid.Parse(item.TenantId), item.Key)).ToList();
    }

    public Task ForgetWipeReportAsync(Guid deviceId)
    {
        return CallVoidAsync("forgetWipeReport", deviceId.ToString("D"));
    }

    public async Task<OfflineStorageInfo> StorageAsync()
    {
        var storage = await CallAsync<StorageEstimate>("storage").ConfigureAwait(false);
        return new OfflineStorageInfo(storage.Usage, storage.Quota, storage.Persisted);
    }

    public Task<bool> PersistAsync()
    {
        return CallAsync<bool>("persist");
    }

    public Task<bool> WatchConnectionAsync<T>(DotNetObjectReference<T> listener)
        where T : class
    {
        return CallAsync<bool>("watchConnection", listener);
    }

    public Task<bool> CacheShellAsync()
    {
        return CallAsync<bool>("cacheShell");
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await (await _module.ConfigureAwait(false)).DisposeAsync().ConfigureAwait(false);
            }
            catch (JSDisconnectedException)
            {
                // The page is closing; there is nothing left to release.
            }
        }
    }

    private async Task<T> CallAsync<T>(string name, params object?[] args)
    {
        var module = await ModuleAsync().ConfigureAwait(false);
        return await module.InvokeAsync<T>(name, args).ConfigureAwait(false);
    }

    private async Task CallVoidAsync(string name, params object?[] args)
    {
        var module = await ModuleAsync().ConfigureAwait(false);
        await module.InvokeVoidAsync(name, args).ConfigureAwait(false);
    }

    private Task<IJSObjectReference> ModuleAsync()
    {
        return _module ??= js.InvokeAsync<IJSObjectReference>("import", "./marking-store.js").AsTask();
    }

    private sealed record StoreStatus(bool HasPin, int FailedAttempts, int MaxAttempts, bool Unlocked);

    private sealed record StoredWipeKey(string DeviceId, string TenantId, string Key);

    private sealed record UnlockResult(bool Unlocked, bool Wiped, int AttemptsLeft);

    private sealed record StorageEstimate(long Usage, long Quota, bool Persisted);
}
