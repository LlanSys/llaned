using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;
using LE.UI.Rcl.Features.Review.Offline.Model;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.JSInterop;

namespace LE.UI.Blazor.Client.Features.Review.Offline;

/// <summary>
/// The offline marking app's state on this device. Copies and their scripts are read from the encrypted store once it is
/// unlocked and kept in memory; every change is written back at once. One lock orders changes, so a mark saved while a
/// sync is running is neither lost nor sent twice.
/// </summary>
internal sealed class OfflineMarkingService(OfflineStore store, OfflineDeviceApi api, TimeProvider clock) : IOfflineMarking, IAsyncDisposable
{
    private const string CopyPrefix = "copy:";
    private const string WipedKey = "wiped";
    private const string NotUnlocked = "Enter your offline PIN first.";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly SemaphoreSlim _reporting = new(1, 1);
    private readonly Dictionary<Guid, OfflineCopy> _copies = [];
    private readonly Dictionary<Guid, Dictionary<Guid, ReviewScriptDetailResponse>> _scripts = [];
    private List<OfflineWipe> _wiped = [];
    private DotNetObjectReference<OfflineMarkingService>? _listener;

    public event Action? Changed;

    public bool IsOnline { get; private set; } = true;

    public bool IsUnlocked
    {
        get; private set;
    }

    public bool IsSyncing
    {
        get; private set;
    }

    public async Task StartAsync()
    {
        if (_listener is not null)
        {
            return;
        }

        _listener = DotNetObjectReference.Create(this);
        IsOnline = await store.WatchConnectionAsync(_listener).ConfigureAwait(false);
        await store.CacheShellAsync().ConfigureAwait(false);
        IsUnlocked = (await store.StatusAsync().ConfigureAwait(false)).Unlocked;
        await ReportWipesAsync().ConfigureAwait(false);
    }

    [JSInvokable]
    public async Task OnConnectionChanged(bool online)
    {
        IsOnline = online;
        Changed?.Invoke();
        await ReportWipesAsync().ConfigureAwait(false);

        if (online && IsUnlocked && (_copies.Count > 0 || _wiped.Count > 0))
        {
            await SyncAsync().ConfigureAwait(false);
        }
    }

    public async Task<OfflineDeviceStatus> GetStatusAsync()
    {
        var status = await store.StatusAsync().ConfigureAwait(false);
        IsUnlocked = status.Unlocked;
        return status;
    }

    public async Task<OfflineOutcome> SetPinAsync(string pin)
    {
        if (OfflinePin.Check(pin, pin) is { } error)
        {
            return OfflineOutcome.Failed(error);
        }

        try
        {
            await store.SetPinAsync(pin).ConfigureAwait(false);
        }
        catch (JSException)
        {
            return OfflineOutcome.Failed("This browser could not set up encrypted storage. Use Chrome or Edge, not a private window.");
        }

        IsUnlocked = true;
        await LoadAsync().ConfigureAwait(false);
        Changed?.Invoke();
        return OfflineOutcome.Done;
    }

    public async Task<OfflineUnlockResult> UnlockAsync(string pin)
    {
        var result = await store.UnlockAsync(pin).ConfigureAwait(false);
        IsUnlocked = result.Unlocked;

        if (result.Unlocked)
        {
            await LoadAsync().ConfigureAwait(false);
        }
        else if (result.Wiped)
        {
            Forget();
            await ReportWipesAsync().ConfigureAwait(false);
        }

        Changed?.Invoke();
        return result;
    }

    public async Task<(OfflineExchange? Exchange, string? Error)> ExchangeAsync(string code, Guid workspaceId)
    {
        // A browser keeps one device per lecturer and workspace, so the copy joins the device it already has.
        var known = IsUnlocked ? _copies.Values.FirstOrDefault(copy => copy.TenantId == workspaceId)?.DeviceToken : null;
        var response = await api.ExchangeAsync(workspaceId, new ExchangeOfflineCodeRequest { Code = code, DeviceToken = known }).ConfigureAwait(false);

        if (response is not { IsSuccess: true, Data: { } exchanged })
        {
            return (null, Message(response, "The link has expired or was already used. Take the batch offline again from the Review page."));
        }

        var token = exchanged.DeviceToken ?? known;

        if (token is null)
        {
            return (null, "This device could not be registered. Take the batch offline again from the Review page.");
        }

        // Kept in clear at once, before the PIN: only this key can end the copy if five wrong PINs delete the store.
        if (!string.IsNullOrEmpty(exchanged.WipeKey))
        {
            await store.KeepWipeKeyAsync(new OfflineWipeKey(exchanged.DeviceId, workspaceId, exchanged.WipeKey)).ConfigureAwait(false);
        }

        return (new OfflineExchange(exchanged.CheckoutId, exchanged.BatchReviewId, workspaceId, exchanged.DeviceId, token, exchanged.ExpiresAt), null);
    }

    public async Task<OfflineOutcome> AddAsync(OfflineExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);

        if (!IsUnlocked)
        {
            return OfflineOutcome.Failed(NotUnlocked);
        }

        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            var copy = _copies.GetValueOrDefault(exchange.CheckoutId) ?? new OfflineCopy { CheckoutId = exchange.CheckoutId };
            copy.BatchReviewId = exchange.BatchReviewId;
            copy.TenantId = exchange.TenantId;
            copy.DeviceId = exchange.DeviceId;
            copy.DeviceToken = exchange.DeviceToken;
            copy.Status = OfflineCopy.Active;
            copy.ExpiresAt = exchange.ExpiresAt;
            _copies[copy.CheckoutId] = copy;
            await SaveCopyAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();
        return OfflineOutcome.Done;
    }

    public async Task<OfflineOutcome> DownloadAsync(Guid checkoutId, IProgress<OfflineDownloadProgress>? progress, CancellationToken ct)
    {
        if (!IsUnlocked)
        {
            return OfflineOutcome.Failed(NotUnlocked);
        }

        if (!_copies.TryGetValue(checkoutId, out var copy))
        {
            return OfflineOutcome.Failed("This batch is not on this device.");
        }

        progress?.Report(new OfflineDownloadProgress("Downloading the batch", 0, 1));
        var response = await api.BundleAsync(copy.TenantId, copy.DeviceToken, checkoutId, ct).ConfigureAwait(false);

        if (response is not { IsSuccess: true, Data: { } bundle })
        {
            return OfflineOutcome.Failed(Message(response, "The batch could not be downloaded."));
        }

        if (bundle.Batch is null)
        {
            await EndAsync(copy, bundle.Checkout).ConfigureAwait(false);
            return OfflineOutcome.Failed(bundle.Checkout.Reason ?? "This copy can no longer be downloaded.");
        }

        var pages = bundle.Scripts.SelectMany(script => Enumerable.Range(1, Math.Max(0, script.PageCount)).Select(page => new OfflinePage(script.Id, page)))
            .ToList();

        var space = await store.StorageAsync().ConfigureAwait(false);
        var needed = OfflineSpace.Estimate(bundle.Scripts.Count, pages.Count);

        if (!OfflineSpace.Fits(needed, space.Usage, space.Quota))
        {
            return OfflineOutcome.Failed($"This batch needs about {OfflineSpace.Megabytes(needed)} and this browser has "
                + $"{OfflineSpace.Megabytes(Math.Max(0, space.Quota - space.Usage))} free. Free some space, then download it again.");
        }

        // Without this the browser may clear the store when space runs low.
        await store.PersistAsync().ConfigureAwait(false);

        await _gate.WaitAsync(ct).ConfigureAwait(false);

        try
        {
            var scripts = bundle.Scripts.ToDictionary(script => script.Id);

            foreach (var script in bundle.Scripts)
            {
                await store.PutAsync(ScriptKey(copy.CheckoutId, script.Id), script).ConfigureAwait(false);
            }

            _scripts[copy.CheckoutId] = scripts;
            copy.Batch = bundle.Batch;
            copy.ScriptIds = bundle.Scripts.Select(script => script.Id).ToList();
            copy.PageCount = pages.Count;
            copy.MissingPages = pages;
            copy.DownloadedAt = clock.GetUtcNow();
            copy.Apply(bundle.Checkout);
            await SaveCopyAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();
        await FetchPagesAsync(copy, progress, ct).ConfigureAwait(false);
        return OfflineOutcome.Done;
    }

    public async Task<IReadOnlyList<OfflineBatchSummary>> GetBatchesAsync()
    {
        if (!IsUnlocked)
        {
            return [];
        }

        var list = new List<OfflineBatchSummary>(_copies.Count);

        foreach (var copy in _copies.Values.OrderBy(item => item.ExpiresAt))
        {
            list.Add(await SummaryAsync(copy).ConfigureAwait(false));
        }

        return list;
    }

    public async Task<OfflineBatchSummary?> GetBatchAsync(Guid batchReviewId)
    {
        var copy = Find(batchReviewId);
        return copy is null ? null : await SummaryAsync(copy).ConfigureAwait(false);
    }

    public async Task<OfflineBatchSummary?> GetBatchForScriptAsync(Guid scriptId)
    {
        var copy = FindByScript(scriptId);
        return copy is null ? null : await SummaryAsync(copy).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OfflineChangeView>> GetChangesToSettleAsync(Guid batchReviewId)
    {
        var copy = Find(batchReviewId);

        if (copy is null)
        {
            return [];
        }

        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        return copy.Changes.Where(change => change.State != OfflineChangeStates.Pending).Select(change =>
        {
            var script = scripts.GetValueOrDefault(change.ScriptId) ?? change.Theirs;
            var student = script is null ? "Script" : ReviewStudent(script);
            return new OfflineChangeView(copy.CheckoutId, change.Key, change.ScriptId, student, OfflineText.What(change, script), change.State,
                change.Message, OfflineText.Mine(change), OfflineText.Theirs(change));
        }).ToList();
    }

    public async Task<OfflineSyncReport> SyncAsync()
    {
        if (!IsUnlocked)
        {
            return new OfflineSyncReport(false, NotUnlocked, 0, 0, 0, 0);
        }

        if (IsSyncing)
        {
            return new OfflineSyncReport(true, "A sync is already running.", 0, 0, 0, 0);
        }

        IsSyncing = true;
        Changed?.Invoke();

        try
        {
            return await RunSyncAsync().ConfigureAwait(false);
        }
        finally
        {
            IsSyncing = false;
            Changed?.Invoke();
        }
    }

    public async Task<OfflineOutcome> ReturnAsync(Guid checkoutId)
    {
        var report = await SyncAsync().ConfigureAwait(false);

        if (!report.Reached)
        {
            return OfflineOutcome.Failed(report.Message);
        }

        if (!_copies.TryGetValue(checkoutId, out var copy))
        {
            // The sync already ended it and removed it.
            return OfflineOutcome.Done;
        }

        var response = await api.ReturnAsync(copy.TenantId, copy.DeviceToken, copy.CheckoutId).ConfigureAwait(false);

        if (!response.IsSuccess && response.Error?.Type != ErrorType.NotFound)
        {
            return OfflineOutcome.Failed(Message(response, "The batch could not be returned."));
        }

        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            await RemoveAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        await ConfirmWipesAsync().ConfigureAwait(false);
        await ForgetDeviceIfEmptyAsync().ConfigureAwait(false);
        Changed?.Invoke();
        return OfflineOutcome.Done;
    }

    public async Task ResolveAsync(Guid checkoutId, string key, bool keepMine)
    {
        if (!_copies.TryGetValue(checkoutId, out var copy))
        {
            return;
        }

        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            var change = copy.Changes.FirstOrDefault(item => item.Key == key);

            if (change is not null && OfflineSync.Resolve(copy, scripts, key, keepMine, NewKey()))
            {
                await store.PutAsync(ScriptKey(copy.CheckoutId, change.ScriptId), scripts[change.ScriptId]).ConfigureAwait(false);
                await SaveCopyAsync(copy).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();

        if (keepMine && IsOnline)
        {
            await SyncAsync().ConfigureAwait(false);
        }
    }

    public async Task DismissAsync(Guid checkoutId, string key)
    {
        if (!_copies.TryGetValue(checkoutId, out var copy))
        {
            return;
        }

        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            if (OfflineSync.Dismiss(copy, key))
            {
                await SaveCopyAsync(copy).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();
    }

    public Task<OfflineStorageInfo> GetStorageAsync()
    {
        return store.StorageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _listener?.Dispose();
        _gate.Dispose();
        _reporting.Dispose();
        await store.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>The batch as the lecturer sees it here, by review id or checkout id.</summary>
    internal async Task<(OfflineCopy Copy, ReviewBatchDetailResponse Batch)?> BatchViewAsync(Guid id)
    {
        var copy = Find(id);

        if (copy?.Batch is not { } batch)
        {
            return null;
        }

        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        var canEdit = copy.CanEdit(clock.GetUtcNow());
        var views = scripts.Values.Select(script => LocalReview.View(script, copy.Changes, canEdit)).ToList();
        return (copy, LocalReview.BatchView(batch, views, canEdit));
    }

    internal async Task<(OfflineCopy Copy, ReviewScriptDetailResponse Script)?> ScriptViewAsync(Guid scriptId)
    {
        var copy = FindByScript(scriptId);

        if (copy is null)
        {
            return null;
        }

        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        return scripts.TryGetValue(scriptId, out var script) ? (copy, LocalReview.View(script, copy.Changes, copy.CanEdit(clock.GetUtcNow()))) : null;
    }

    /// <summary>Checks a change against the script as the lecturer sees it, then queues it to sync.</summary>
    internal async Task<AppResponse<ReviewScriptDetailResponse>> ChangeAsync(OfflineChange change)
    {
        var copy = FindByScript(change.ScriptId);

        if (copy is null)
        {
            return AppResponses.NotFound<ReviewScriptDetailResponse>("This script is not on this device.");
        }

        if (!copy.CanEdit(clock.GetUtcNow()))
        {
            return AppResponses.Failure<ReviewScriptDetailResponse>(copy.State(clock.GetUtcNow()) == OfflineCopy.Expired
                ? "This offline copy has expired. Sync it to send your changes; it can no longer be changed."
                : "This offline copy has ended. Sync it to send your changes.");
        }

        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            if (!scripts.TryGetValue(change.ScriptId, out var script))
            {
                return AppResponses.NotFound<ReviewScriptDetailResponse>("This script is not on this device.");
            }

            var current = LocalReview.View(script, copy.Changes, canEdit: true);
            var result = LocalReview.Apply(current, change);

            if (result.Script is null)
            {
                return AppResponses.Failure<ReviewScriptDetailResponse>(result.Error ?? "This change cannot be made.");
            }

            change.Key = NewKey();
            change.ScriptRowVersion = script.RowVersion;
            change.MadeAt = clock.GetUtcNow();
            change.State = OfflineChangeStates.Pending;
            copy.Changes.Add(change);
            await SaveCopyAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();
        var view = await ScriptViewAsync(change.ScriptId).ConfigureAwait(false);
        return AppResponses.Success("Saved on this device.", view?.Script);
    }

    internal async Task<byte[]?> PageAsync(Guid scriptId, int page)
    {
        var copy = FindByScript(scriptId);
        return copy is null ? null : await store.GetBytesAsync(PageKey(copy.CheckoutId, scriptId, page)).ConfigureAwait(false);
    }

    private static string CopyKey(Guid checkoutId)
    {
        return $"{CopyPrefix}{checkoutId:N}";
    }

    private static string ScriptKey(Guid checkoutId, Guid scriptId)
    {
        return $"script:{checkoutId:N}:{scriptId:N}";
    }

    private static string PageKey(Guid checkoutId, Guid scriptId, int page)
    {
        return $"page:{checkoutId:N}:{scriptId:N}:{page}";
    }

    private static string NewKey()
    {
        return Guid.CreateVersion7().ToString("N");
    }

    private static string Message<T>(AppResponse<T> response, string fallback)
    {
        return response.Error?.Message ?? response.Message ?? fallback;
    }

    private static string ReviewStudent(ReviewScriptDetailResponse script)
    {
        var number = string.IsNullOrWhiteSpace(script.RegistrationNumber) ? "Script" : script.RegistrationNumber;
        return string.IsNullOrWhiteSpace(script.StudentName) ? number : $"{number} · {script.StudentName}";
    }

    private async Task<OfflineSyncReport> RunSyncAsync()
    {
        int applied = 0, conflicts = 0, refused = 0, wiped = 0;
        var reasons = new List<string>();
        var removed = new List<OfflineRemoval>();
        var groups = _copies.Values.Select(copy => (copy.TenantId, copy.DeviceToken))
            .Concat(_wiped.Select(wipe => (wipe.TenantId, wipe.DeviceToken))).Distinct().ToList();

        foreach (var (tenantId, token) in groups)
        {
            var copies = _copies.Values.Where(copy => copy.TenantId == tenantId && copy.DeviceToken == token).ToList();
            var confirmed = _wiped.Where(wipe => wipe.TenantId == tenantId && wipe.DeviceToken == token).ToList();
            var changes = copies.SelectMany(OfflineSync.Pending).ToList();
            var first = true;

            // Up to the server's limit per request; the first also asks after every copy and confirms wipes.
            for (var offset = 0; first || offset < changes.Count; offset += OfflineMarking.MaxChangesPerSync)
            {
                var request = new OfflineSyncRequest
                {
                    Changes = changes.Skip(offset).Take(OfflineMarking.MaxChangesPerSync).ToList(),
                    CheckoutIds = first ? copies.Select(copy => copy.CheckoutId).ToList() : [],
                    WipedCheckoutIds = first ? confirmed.Select(wipe => wipe.CheckoutId).ToList() : []
                };

                var response = await api.SyncAsync(tenantId, token, request).ConfigureAwait(false);

                if (response is not { IsSuccess: true, Data: { } synced })
                {
                    if (response.Error?.Type == ErrorType.DependencyUnavailable)
                    {
                        return new OfflineSyncReport(false, Message(response, OfflineDeviceApi.Unreachable), applied, conflicts, refused, wiped);
                    }

                    reasons.Add(Message(response, "The server refused the sync."));
                    break;
                }

                if (first)
                {
                    await ForgetWipesAsync(confirmed).ConfigureAwait(false);
                }

                first = false;

                foreach (var copy in copies.Where(item => _copies.ContainsKey(item.CheckoutId)))
                {
                    var outcome = await ApplyAsync(copy, synced).ConfigureAwait(false);
                    applied += outcome.Applied;
                    conflicts += outcome.Conflicts;
                    refused += outcome.Refused;

                    if (outcome.Wipe)
                    {
                        wiped++;
                        removed.Add(new OfflineRemoval(copy.Batch?.Summary.CourseCode ?? "A batch", copy.Reason));
                    }
                }
            }
        }

        await ConfirmWipesAsync().ConfigureAwait(false);

        foreach (var copy in _copies.Values.Where(item => item.CanEdit(clock.GetUtcNow()) && item.MissingPages.Count > 0).ToList())
        {
            await FetchPagesAsync(copy, null, CancellationToken.None).ConfigureAwait(false);
        }

        await ForgetDeviceIfEmptyAsync().ConfigureAwait(false);
        return new OfflineSyncReport(true, OfflineText.SyncSummary(applied, conflicts, refused, removed, reasons), applied, conflicts, refused, wiped);
    }

    private async Task<OfflineSyncResult> ApplyAsync(OfflineCopy copy, OfflineSyncResponse synced)
    {
        var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            var state = synced.Checkouts.FirstOrDefault(item => item.CheckoutId == copy.CheckoutId);
            var outcome = OfflineSync.Apply(copy, scripts, synced.Results, state);

            if (outcome.Wipe)
            {
                await RemoveAsync(copy).ConfigureAwait(false);
                return outcome;
            }

            foreach (var scriptId in outcome.ChangedScripts.Where(scripts.ContainsKey))
            {
                await store.PutAsync(ScriptKey(copy.CheckoutId, scriptId), scripts[scriptId]).ConfigureAwait(false);
            }

            await SaveCopyAsync(copy).ConfigureAwait(false);
            return outcome;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Tells the server which copies this device deleted, so it can record the wipe.</summary>
    private async Task ConfirmWipesAsync()
    {
        foreach (var group in _wiped.GroupBy(wipe => (wipe.TenantId, wipe.DeviceToken)).ToList())
        {
            var request = new OfflineSyncRequest { WipedCheckoutIds = group.Select(wipe => wipe.CheckoutId).ToList() };
            var response = await api.SyncAsync(group.Key.TenantId, group.Key.DeviceToken, request).ConfigureAwait(false);

            // Unreachable: try again next time. Refused (the device is gone): there is nothing left to tell.
            if (response.IsSuccess || response.Error?.Type != ErrorType.DependencyUnavailable)
            {
                await ForgetWipesAsync(group.ToList()).ConfigureAwait(false);
            }
        }
    }

    private async Task ForgetWipesAsync(List<OfflineWipe> confirmed)
    {
        if (confirmed.Count == 0)
        {
            return;
        }

        _wiped = _wiped.Except(confirmed).ToList();
        await store.PutAsync(WipedKey, _wiped).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends the wipe reports five wrong PINs left behind, so the server ends the copies that were on this device and the
    /// lecturer can take those batches again. A report the server settles is forgotten; one it could not take waits for
    /// the next time the app is online.
    /// </summary>
    private async Task ReportWipesAsync()
    {
        if (!IsOnline || !await _reporting.WaitAsync(0).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            foreach (var report in await store.PendingWipeReportsAsync().ConfigureAwait(false))
            {
                var response = await api.ReportWipeAsync(report.TenantId, report.Key).ConfigureAwait(false);

                if (OfflineWipeReports.Settled(response))
                {
                    await store.ForgetWipeReportAsync(report.DeviceId).ConfigureAwait(false);
                }
            }
        }
        catch (JSException)
        {
            // The store could not be read; the reports stay for the next time.
        }
        finally
        {
            _reporting.Release();
        }
    }

    /// <summary>With no batch left, nothing needs the device token or the PIN, so the whole store goes.</summary>
    private async Task ForgetDeviceIfEmptyAsync()
    {
        if (_copies.Count > 0 || _wiped.Count > 0)
        {
            return;
        }

        await store.WipeAsync().ConfigureAwait(false);
        Forget();
    }

    private async Task EndAsync(OfflineCopy copy, OfflineCheckoutStateResponse state)
    {
        await _gate.WaitAsync().ConfigureAwait(false);

        try
        {
            copy.Apply(state);
            await RemoveAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        await ConfirmWipesAsync().ConfigureAwait(false);
        await ForgetDeviceIfEmptyAsync().ConfigureAwait(false);
        Changed?.Invoke();
    }

    /// <summary>Deletes the copy's data and remembers to tell the server. Call inside the lock.</summary>
    private async Task RemoveAsync(OfflineCopy copy)
    {
        await store.RemoveAsync($"page:{copy.CheckoutId:N}:").ConfigureAwait(false);
        await store.RemoveAsync($"script:{copy.CheckoutId:N}:").ConfigureAwait(false);
        await store.RemoveAsync(CopyKey(copy.CheckoutId)).ConfigureAwait(false);
        _copies.Remove(copy.CheckoutId);
        _scripts.Remove(copy.CheckoutId);
        _wiped.Add(new OfflineWipe(copy.CheckoutId, copy.TenantId, copy.DeviceToken));
        await store.PutAsync(WipedKey, _wiped).ConfigureAwait(false);
    }

    private async Task FetchPagesAsync(OfflineCopy copy, IProgress<OfflineDownloadProgress>? progress, CancellationToken ct)
    {
        var missing = copy.MissingPages.ToList();
        var done = copy.PageCount - missing.Count;

        foreach (var page in missing)
        {
            if (ct.IsCancellationRequested || !_copies.ContainsKey(copy.CheckoutId))
            {
                break;
            }

            progress?.Report(new OfflineDownloadProgress("Downloading page images", done, copy.PageCount));
            var bytes = await api.PageAsync(copy.TenantId, copy.DeviceToken, copy.CheckoutId, page.ScriptId, page.Page, ct).ConfigureAwait(false);

            if (bytes is null)
            {
                continue;
            }

            await store.PutBytesAsync(PageKey(copy.CheckoutId, page.ScriptId, page.Page), bytes).ConfigureAwait(false);
            copy.MissingPages.Remove(page);
            done++;

            if (done % 10 == 0)
            {
                await SaveCopyAsync(copy).ConfigureAwait(false);
            }
        }

        progress?.Report(new OfflineDownloadProgress("Downloading page images", done, copy.PageCount));

        if (_copies.ContainsKey(copy.CheckoutId))
        {
            await SaveCopyAsync(copy).ConfigureAwait(false);
        }

        Changed?.Invoke();
    }

    private async Task<OfflineBatchSummary> SummaryAsync(OfflineCopy copy)
    {
        var now = clock.GetUtcNow();
        var approved = 0;

        if (copy.IsDownloaded)
        {
            var scripts = await ScriptsAsync(copy).ConfigureAwait(false);
            approved = scripts.Values.Count(script => LocalReview.View(script, copy.Changes, canEdit: false).Status == "Approved");
        }

        var summary = copy.Batch?.Summary;
        return new OfflineBatchSummary(copy.CheckoutId, copy.BatchReviewId, summary?.CourseCode ?? "Batch", summary?.ExamTitle ?? "Not downloaded yet",
            copy.State(now), copy.ExpiresAt, copy.LastSyncAt, copy.ScriptIds.Count, approved, copy.Changes.Count,
            copy.Count(OfflineChangeStates.Conflict), copy.Count(OfflineChangeStates.Refused), copy.MissingPages.Count, copy.IsDownloaded, copy.Reason);
    }

    private async Task LoadAsync()
    {
        _copies.Clear();
        _scripts.Clear();

        foreach (var key in await store.KeysAsync(CopyPrefix).ConfigureAwait(false))
        {
            if (await store.GetAsync<OfflineCopy>(key).ConfigureAwait(false) is { } copy)
            {
                _copies[copy.CheckoutId] = copy;
            }
        }

        _wiped = await store.GetAsync<List<OfflineWipe>>(WipedKey).ConfigureAwait(false) ?? [];
    }

    private async Task<Dictionary<Guid, ReviewScriptDetailResponse>> ScriptsAsync(OfflineCopy copy)
    {
        if (_scripts.TryGetValue(copy.CheckoutId, out var loaded))
        {
            return loaded;
        }

        var scripts = new Dictionary<Guid, ReviewScriptDetailResponse>();

        foreach (var scriptId in copy.ScriptIds)
        {
            if (await store.GetAsync<ReviewScriptDetailResponse>(ScriptKey(copy.CheckoutId, scriptId)).ConfigureAwait(false) is { } script)
            {
                scripts[scriptId] = script;
            }
        }

        _scripts[copy.CheckoutId] = scripts;
        return scripts;
    }

    private Task SaveCopyAsync(OfflineCopy copy)
    {
        return store.PutAsync(CopyKey(copy.CheckoutId), copy);
    }

    private OfflineCopy? Find(Guid id)
    {
        return _copies.Values.FirstOrDefault(copy => copy.BatchReviewId == id && copy.IsDownloaded) ?? _copies.GetValueOrDefault(id);
    }

    private OfflineCopy? FindByScript(Guid scriptId)
    {
        return _copies.Values.FirstOrDefault(copy => copy.ScriptIds.Contains(scriptId));
    }

    private void Forget()
    {
        IsUnlocked = false;
        _copies.Clear();
        _scripts.Clear();
        _wiped = [];
    }
}
