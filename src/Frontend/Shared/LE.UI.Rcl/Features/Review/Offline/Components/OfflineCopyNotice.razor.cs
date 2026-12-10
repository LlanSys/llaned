using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Components;

/// <summary>
/// Above an offline batch or script: whether the copy is active, expired or ended, what is not synced, Sync Now, and the
/// changes the lecturer must settle (conflicts: Keep Mine or Use Theirs; refusals: Dismiss).
/// </summary>
public partial class OfflineCopyNotice : IDisposable
{
    private OfflineBatchSummary? _copy;
    private IReadOnlyList<OfflineChangeView> _changes = [];
    private bool _busy;

    /// <summary>The batch, or leave empty and give the script.</summary>
    [Parameter]
    public Guid? BatchReviewId
    {
        get; set;
    }

    /// <summary>On a script page: only this script's changes are listed.</summary>
    [Parameter]
    public Guid? ScriptId
    {
        get; set;
    }

    [Inject]
    private IOfflineMarking Offline { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    public void Dispose()
    {
        Offline.Changed -= OnChanged;
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized()
    {
        Offline.Changed += OnChanged;
    }

    protected override Task OnParametersSetAsync()
    {
        return LoadAsync();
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
        var had = _copy is not null;
        _copy = BatchReviewId is { } batch ? await Offline.GetBatchAsync(batch)
            : ScriptId is { } script ? await Offline.GetBatchForScriptAsync(script) : null;

        // A sync removed the copy (it ended or was returned): there is nothing left to show here.
        if (had && _copy is null)
        {
            Navigation.NavigateTo("/marking");
            return;
        }

        var changes = _copy is null ? [] : await Offline.GetChangesToSettleAsync(_copy.BatchReviewId);
        _changes = ScriptId is { } only ? changes.Where(change => change.ScriptId == only).ToList() : changes;
    }

    private async Task SyncAsync()
    {
        var report = await Offline.SyncAsync();
        Snackbar.Add(report.Message, !report.Reached ? Severity.Warning : report.Conflicts + report.Refused > 0 ? Severity.Warning : Severity.Success);
    }

    private async Task ResolveAsync(OfflineChangeView change, bool keepMine)
    {
        _busy = true;
        await Offline.ResolveAsync(change.CheckoutId, change.Key, keepMine);
        _busy = false;
        var done = !keepMine ? "The server's version is kept."
            : Offline.IsOnline ? "Your change was sent again on the latest version." : "Your change is sent again at the next sync.";

        Snackbar.Add(done, Severity.Info);
    }

    private async Task DismissAsync(OfflineChangeView change)
    {
        _busy = true;
        await Offline.DismissAsync(change.CheckoutId, change.Key);
        _busy = false;
    }
}
