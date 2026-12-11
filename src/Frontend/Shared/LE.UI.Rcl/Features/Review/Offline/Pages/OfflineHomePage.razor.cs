using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Pages;

/// <summary>
/// The offline app's start page: the batches on this device with expiry, changes not yet synced and their state, Sync Now
/// and Return (sync, then remove from the device).
/// </summary>
public partial class OfflineHomePage : IDisposable
{
    private IReadOnlyList<OfflineBatchSummary> _batches = [];
    private OfflineStorageInfo? _storage;
    private OfflineSyncReport? _report;
    private OfflineDownloadProgress? _progress;
    private bool _busy;

    [Inject]
    private IOfflineMarking Offline { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    public void Dispose()
    {
        Offline.Changed -= OnChanged;
        GC.SuppressFinalize(this);
    }

    protected override async Task OnInitializedAsync()
    {
        Offline.Changed += OnChanged;
        await LoadAsync();
    }

    private void OnChanged()
    {
        _ = InvokeAsync(async () =>
        {
            await LoadAsync();
            StateHasChanged();
        });
    }

    private async Task LoadAsync()
    {
        if (!Offline.IsUnlocked)
        {
            return;
        }

        _batches = await Offline.GetBatchesAsync();
        _storage = await Offline.GetStorageAsync();
    }

    private async Task SyncAsync()
    {
        _report = await Offline.SyncAsync();
    }

    private async Task DownloadAsync(OfflineBatchSummary batch)
    {
        _busy = true;
        var progress = new Progress<OfflineDownloadProgress>(step =>
        {
            _progress = step;
            StateHasChanged();
        });

        var outcome = await Offline.DownloadAsync(batch.CheckoutId, progress, CancellationToken.None);
        _busy = false;
        _progress = null;

        if (!outcome.Succeeded)
        {
            Snackbar.Add(outcome.Error ?? "The batch could not be downloaded.", Severity.Error);
        }
    }

    private async Task ReturnAsync(OfflineBatchSummary batch)
    {
        var lost = batch.Conflicts + batch.Refused;
        var text = "Your changes are synced first, then the batch is removed from this device.";

        if (lost > 0)
        {
            text += lost == 1
                ? " One change that cannot be synced (a conflict or a refusal) will be lost."
                : $" {lost} changes that cannot be synced (conflicts or refusals) will be lost.";
        }

        var confirmed = await Dialogs.ShowMessageBoxAsync("Return Batch", text, yesText: "Return", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        _busy = true;
        var outcome = await Offline.ReturnAsync(batch.CheckoutId);
        _busy = false;

        if (outcome.Succeeded)
        {
            Snackbar.Add("Batch returned and removed from this device.", Severity.Success);
        }
        else
        {
            Snackbar.Add(outcome.Error ?? "The batch could not be returned.", Severity.Error);
        }
    }
}
