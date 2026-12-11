using LE.SharedKernel.Features.Review.Offline.Dtos;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Components;

/// <summary>
/// Asks for a device name and, before the lecturer's first download, for the data-protection notice. When the lecturer's
/// own copy of the batch is still active on another device (<see cref="HeldOn"/>), it offers to end that copy and take the
/// batch here, warning that changes not synced there are lost.
/// </summary>
public partial class TakeOfflineDialog
{
    private string? _deviceLabel;
    private bool _accepted;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Parameter]
    public bool ShowNotice
    {
        get; set;
    }

    /// <summary>The device holding the lecturer's active copy of this batch, or null when there is none.</summary>
    [Parameter]
    public string? HeldOn
    {
        get; set;
    }

    private void Confirm()
    {
        var label = string.IsNullOrWhiteSpace(_deviceLabel) ? null : _deviceLabel.Trim();
        Dialog.Close(DialogResult.Ok(new TakeOfflineRequest
        {
            DeviceLabel = label,
            NoticeAccepted = ShowNotice && _accepted,
            ReplaceOwnCopy = HeldOn is not null
        }));
    }

    private void Cancel()
    {
        Dialog.Cancel();
    }
}
