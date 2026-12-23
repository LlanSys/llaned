using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline.Pages;

/// <summary>
/// Review managers' view of offline marking: every offline copy with Revoke, and the lecturers blocked from taking batches
/// offline. The institution turns offline marking on or off in Organization Settings.
/// </summary>
public partial class OfflineMarkingSettingsPage
{
    private IReadOnlyList<OfflineCheckoutResponse> _copies = [];
    private IReadOnlyList<OfflineBlockResponse> _blocks = [];
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private int _tab;
    private int _copyPage = 1;
    private int _copyTotal;
    private bool _showEnded;
    private bool _busy;
    private bool _blocking;
    private string? _blockUserId;
    private string? _blockReason;

    [Inject]
    private IOfflineCheckoutsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanManage => Access.Can(ReviewAccess.ManageAll);

    protected override Task OnInitializedAsync()
    {
        return CanManage ? LoadAsync() : Task.CompletedTask;
    }

    private async Task LoadAsync()
    {
        _busy = true;
        var copies = await Client.GetCheckoutsAsync(null, current: !_showEnded, mine: false, _copyPage, Presentation.PageSize);
        var blocks = await Client.GetBlocksAsync();
        _busy = false;

        if (!copies.IsSuccess || !blocks.IsSuccess)
        {
            Snackbar.Add(copies.Message ?? blocks.Message ?? "Could not load offline marking.", Severity.Warning);
        }

        if (copies is { IsSuccess: true, Data: { } page })
        {
            _copies = page.Items;
            _copyTotal = page.TotalRecords;
            _copyPage = page.Page;
        }

        _blocks = blocks.Data ?? _blocks;

        var ids = _copies.Select(copy => copy.UserId).Concat(_blocks.Select(block => block.UserId)).Concat(_blocks.Select(block => block.BlockedBy))
            .Distinct(StringComparer.Ordinal).ToList();

        _users = ids.Count == 0 ? _users : await Users.ResolveAsync(ids, CancellationToken.None);
    }

    private string Name(string userId)
    {
        return _users.TryGetValue(userId, out var user) ? user.DisplayName : userId;
    }

    private Task ShowEndedAsync(bool value)
    {
        _showEnded = value;
        _copyPage = 1;
        return LoadAsync();
    }

    private Task CopyPageAsync(int page)
    {
        _copyPage = page;
        return LoadAsync();
    }

    private void StartBlock()
    {
        _blocking = true;
        _blockUserId = null;
        _blockReason = null;
    }

    private async Task RevokeAsync(OfflineCheckoutResponse copy)
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Revoke Offline Copy",
            $"{Name(copy.UserId)}'s copy of {copy.CourseCode} on {copy.DeviceLabel} is wiped the next time that device connects. Changes made there and not yet synced are lost.",
            yesText: "Revoke", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        var response = await Client.RevokeAsync(copy.Id, null);
        await AfterAsync(response.IsSuccess, response.Message ?? response.Error?.Message, "Copy revoked.");
    }

    private async Task BlockAsync()
    {
        if (string.IsNullOrWhiteSpace(_blockUserId))
        {
            return;
        }

        _busy = true;
        var response = await Client.BlockAsync(new OfflineBlockRequest { UserId = _blockUserId, Reason = _blockReason });
        _busy = false;

        if (response.IsSuccess)
        {
            _blocking = false;
        }

        await AfterAsync(response.IsSuccess, response.Message ?? response.Error?.Message, "Lecturer blocked. Their offline copies are revoked.");
    }

    private async Task UnblockAsync(OfflineBlockResponse block)
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Unblock Lecturer", $"{Name(block.UserId)} can take batches offline again.",
            yesText: "Unblock", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        var response = await Client.UnblockAsync(block.UserId);
        await AfterAsync(response.IsSuccess, response.Message ?? response.Error?.Message, "Lecturer unblocked.");
    }

    private async Task AfterAsync(bool succeeded, string? message, string done)
    {
        if (succeeded)
        {
            Snackbar.Add(done, Severity.Success);
            await LoadAsync();
        }
        else
        {
            Snackbar.Add(message ?? "Could not complete the step.", Severity.Error);
        }
    }
}
