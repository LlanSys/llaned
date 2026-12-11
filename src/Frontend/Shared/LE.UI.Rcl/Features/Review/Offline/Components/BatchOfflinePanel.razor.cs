using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Offline.Model;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Components;

/// <summary>
/// The online batch page's offline part: Take Offline for the batch's Lead or Assistant while it is being reviewed, and
/// the user's own copies of it with Revoke. When their copy is still active on another device (lost, broken, or wiped
/// while offline), Take Offline offers to end that copy and take the batch here. The API decides who may take a batch
/// offline; this only hides the button when it cannot work.
/// </summary>
public partial class BatchOfflinePanel
{
    private IReadOnlyList<OfflineCheckoutResponse> _copies = [];
    private ReviewBatchDetailResponse? _loadedFor;
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public ReviewBatchDetailResponse Batch { get; set; } = default!;

    [Inject]
    private IOfflineCheckoutsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    private bool CanTake => Batch.Permissions.CanMark && Batch.Summary.Status is "Reviewing" or "Returned";

    protected override async Task OnParametersSetAsync()
    {
        if (ReferenceEquals(_loadedFor, Batch))
        {
            return;
        }

        _loadedFor = Batch;
        _copies = Batch.MyOfflineCopies > 0 ? await MyCopiesAsync(Batch.Summary.Id, current: true) : [];
    }

    private async Task<IReadOnlyList<OfflineCheckoutResponse>> MyCopiesAsync(Guid? batchId, bool current)
    {
        var response = await Client.GetCheckoutsAsync(batchId, current);
        var me = await Client.GetUserIdAsync();

        if (!response.IsSuccess || response.Data is null || me is null)
        {
            return [];
        }

        // Review managers see everyone's copies; this panel is about the user's own.
        return response.Data.Where(copy => string.Equals(copy.UserId, me, StringComparison.Ordinal)).ToList();
    }

    private async Task TakeAsync()
    {
        _busy = true;

        try
        {
            // Every copy the lecturer ever took followed the notice, so having one means it was accepted.
            var showNotice = (await MyCopiesAsync(null, current: false)).Count == 0;
            var heldOn = OfflineWipeReports.Holding(_copies, Clock.GetUtcNow())?.DeviceLabel;

            while (true)
            {
                var request = await AskAsync(showNotice, heldOn);

                if (request is null)
                {
                    return;
                }

                request.BatchId = Batch.Summary.Id;
                var response = await Client.TakeOfflineAsync(request);

                if (response is { IsSuccess: true, Data: { } taken })
                {
                    await OpenOfflineAppAsync(taken);
                    return;
                }

                var message = response.Message ?? response.Error?.Message ?? "Could not take the batch offline.";

                // A copy appeared since the page loaded (taken in another tab or on another device): offer to replace it.
                if (heldOn is null && OfflineWipeReports.IsHeldElsewhere(response))
                {
                    _copies = await MyCopiesAsync(Batch.Summary.Id, current: true);
                    heldOn = OfflineWipeReports.Holding(_copies, Clock.GetUtcNow())?.DeviceLabel ?? "another device";
                    continue;
                }

                if (!showNotice && message.Contains("notice", StringComparison.OrdinalIgnoreCase))
                {
                    showNotice = true;
                    continue;
                }

                Snackbar.Add(message, Severity.Error);
                return;
            }
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task<TakeOfflineRequest?> AskAsync(bool showNotice, string? heldOn)
    {
        var parameters = new DialogParameters<TakeOfflineDialog>
        {
            { dialog => dialog.ShowNotice, showNotice },
            { dialog => dialog.HeldOn, heldOn }
        };

        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, CloseOnEscapeKey = true };
        var dialog = await Dialogs.ShowAsync<TakeOfflineDialog>("Take Batch Offline", parameters, options);
        var result = await dialog.Result;
        return result is { Canceled: false, Data: TakeOfflineRequest request } ? request : null;
    }

    /// <summary>The offline app is the WebAssembly area, so it opens with a full page load. The code works once, for a minute.</summary>
    private async Task OpenOfflineAppAsync(TakeOfflineResponse taken)
    {
        var workspace = await Client.GetWorkspaceIdAsync();

        if (workspace is null)
        {
            Snackbar.Add("Sign in again, then take the batch offline.", Severity.Warning);
            return;
        }

        Navigation.NavigateTo($"/marking/take?code={Uri.EscapeDataString(taken.Code)}&workspace={workspace:D}", forceLoad: true);
    }

    private async Task RevokeAsync(OfflineCheckoutResponse copy)
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Revoke Offline Copy",
            $"The copy on {copy.DeviceLabel} is wiped the next time that device connects. Changes made there and not yet synced are lost.",
            yesText: "Revoke", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        _busy = true;
        var response = await Client.RevokeAsync(copy.Id, null);
        _busy = false;

        if (!response.IsSuccess)
        {
            Snackbar.Add(response.Message ?? response.Error?.Message ?? "Could not revoke the copy.", Severity.Error);
            return;
        }

        Snackbar.Add("Copy revoked.", Severity.Success);
        _copies = await MyCopiesAsync(Batch.Summary.Id, current: true);
    }
}
