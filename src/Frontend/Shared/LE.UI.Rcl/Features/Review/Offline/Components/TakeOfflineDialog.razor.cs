using LE.SharedKernel.Features.Review.Offline.Dtos;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Components;

/// <summary>Asks for a device name and, before the lecturer's first download, for the data-protection notice.</summary>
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

    private void Confirm()
    {
        var label = string.IsNullOrWhiteSpace(_deviceLabel) ? null : _deviceLabel.Trim();
        Dialog.Close(DialogResult.Ok(new TakeOfflineRequest { DeviceLabel = label, NoticeAccepted = ShowNotice && _accepted }));
    }

    private void Cancel()
    {
        Dialog.Cancel();
    }
}
