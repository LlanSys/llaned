using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Batches.Components;

/// <summary>
/// One batch under review: its scripts, unsettled flags, moderation sample and history, with the next step for its status.
/// Offline it shows the scripts and flags only; batch steps stay online.
/// </summary>
public partial class ReviewBatchView
{
    private ReviewBatchDetailResponse? _batch;
    private IReadOnlyList<BulkSkipResponse> _skipped = [];
    private string? _asking;
    private string? _comment;
    private bool _busy;
    private bool _notFound;
    private Guid _loadedId;

    [Parameter]
    public Guid BatchId
    {
        get; set;
    }

    [Parameter]
    public ReviewLinks Links { get; set; } = ReviewLinks.Online;

    /// <summary>Notices the host puts above the tabs, such as the offline app's sync state.</summary>
    [Parameter]
    public RenderFragment? HeaderContent
    {
        get; set;
    }

    [Inject]
    private IReviewClient Client { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    /// <summary>Links from grading carry the intake batch's id, so actions use the loaded review's own.</summary>
    private Guid ReviewId => _batch?.Summary.Id ?? BatchId;

    private string? Status => _batch?.Summary.Status;

    private bool CanEdit => !Links.IsOffline && _batch?.Permissions.CanMark == true && Status is "Reviewing" or "Returned";

    private bool CanModerate => !Links.IsOffline && Status == "InModeration" && _batch?.Permissions.CanModerate == true;

    private bool CanReopen => !Links.IsOffline && _batch?.Permissions.CanReopen == true && Status is "InSecondMarking" or "InModeration" or "Final" or "Released";

    private bool MarksHidden => _batch?.SecondMarking?.MarksHidden == true;

    private bool HasSecondMarking => _batch?.SecondMarking is { Scope: not "Off" };

    private string SubmitLabel => HasSecondMarking ? "Submit" : "Submit For Moderation";

    /// <summary>Scripts in second marking whose next step is the user's.</summary>
    private IReadOnlyList<SecondMarkingSummaryResponse> Waiting => _batch?.SecondMarking?.Scripts.Where(item => item.WaitsForYou).ToList() ?? [];

    private string NotFoundText => Links.IsOffline
        ? "This batch is not on this device."
        : "This batch is not ready for review, or you cannot see it.";

    protected override Task OnParametersSetAsync()
    {
        if (_loadedId == BatchId)
        {
            return Task.CompletedTask;
        }

        _loadedId = BatchId;
        return LoadAsync();
    }

    /// <summary>Loads the batch again, for example after the offline app synced it.</summary>
    public Task RefreshAsync()
    {
        return InvokeAsync(async () =>
        {
            await LoadAsync();
            StateHasChanged();
        });
    }

    private async Task LoadAsync()
    {
        var response = await Client.GetBatchAsync(BatchId);
        _notFound = !response.IsSuccess;

        if (response.IsSuccess)
        {
            _batch = response.Data;
        }
        else if (_batch is not null)
        {
            Snackbar.Add(ReviewUi.Message(response, "Could not load the batch."), Severity.Warning);
        }
    }

    /// <summary>The sitting for the heading, with its trailing separator, so batches of the same exam can be told apart.</summary>
    private string Sitting(ReviewBatchSummaryResponse summary)
    {
        if (summary is { Source: "StudentSubmission", DueAt: { } due })
        {
            return $"Student submissions due {Presentation.FormatInstant(due)} · ";
        }

        if (summary.SittingDate is not { } date)
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(summary.Venue) ? $"{Presentation.FormatDate(date)} · " : $"{Presentation.FormatDate(date)}, {summary.Venue} · ";
    }

    private void Ask(string action)
    {
        _asking = action;
        _comment = null;
    }

    private async Task ApproveUnflaggedAsync()
    {
        _busy = true;
        var response = await Client.ApproveUnflaggedAsync(ReviewId);
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data.Batch;
            _skipped = response.Data.Skipped;
            Snackbar.Add($"Scripts approved: {response.Data.Approved}.", Severity.Success);
            return;
        }

        await ShowFailureAsync(response);
    }

    private async Task SubmitAsync()
    {
        if (await ConfirmAsync(HasSecondMarking ? "Submit Marks" : "Submit For Moderation", SubmitWarning(_batch?.OfflineCopies ?? 0), "Submit"))
        {
            await RunAsync(version => Client.SubmitAsync(ReviewId, version),
                () => Status == "InSecondMarking" ? "Sent for second marking." : "Submitted for moderation.");
        }
    }

    /// <summary>Copies of the batch on devices can no longer sync once it is submitted, so the lecturer hears that first.</summary>
    private static string SubmitWarning(int offlineCopies)
    {
        return offlineCopies switch
        {
            0 => "Marks lock until moderation ends.",
            1 => "Marks lock until moderation ends. One offline copy of this batch is on a device: changes not yet synced from it will be refused once it is submitted.",
            _ => $"Marks lock until moderation ends. {offlineCopies} offline copies of this batch are on devices: changes not yet synced from them will be refused once it is submitted."
        };
    }

    private async Task AcceptAsync()
    {
        if (await ConfirmAsync("Accept Marks", "The marks become final.", "Accept"))
        {
            await RunAsync(version => Client.AcceptAsync(ReviewId, version), "Marks accepted.");
        }
    }

    private async Task ReleaseAsync()
    {
        if (await ConfirmAsync("Release Marks", "Students will see their marks and comments.", "Release"))
        {
            await RunAsync(version => Client.ReleaseAsync(ReviewId, version), "Marks released.");
        }
    }

    private Task AddToSampleAsync(Guid scriptId)
    {
        return RunAsync(version => Client.AddToSampleAsync(ReviewId, new AddToSampleRequest { ScriptId = scriptId, RowVersion = version }),
            "Added to the sample.");
    }

    private async Task ConfirmAsync()
    {
        var comment = _comment ?? string.Empty;

        if (_asking == "Return")
        {
            await RunAsync(version => Client.ReturnAsync(ReviewId, comment, version), "Batch returned.");
        }
        else
        {
            await RunAsync(version => Client.ReopenAsync(ReviewId, comment, version), "Batch reopened.");
        }
    }

    private async Task<bool> ConfirmAsync(string title, string text, string yes)
    {
        return await Dialogs.ShowMessageBoxAsync(title, text, yesText: yes, cancelText: "Cancel") == true;
    }

    private Task RunAsync(Func<string, Task<AppResponse<ReviewBatchDetailResponse>>> action, string done)
    {
        return RunAsync(action, () => done);
    }

    private async Task RunAsync(Func<string, Task<AppResponse<ReviewBatchDetailResponse>>> action, Func<string> done)
    {
        if (_batch is null)
        {
            return;
        }

        _busy = true;
        var response = await action(_batch.RowVersion);
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data;
            _asking = null;
            _skipped = [];
            Snackbar.Add(done(), Severity.Success);
            return;
        }

        await ShowFailureAsync(response);
    }

    private async Task ShowFailureAsync<T>(AppResponse<T> response)
    {
        var conflict = ReviewUi.IsConflict(response);
        Snackbar.Add(ReviewUi.Message(response, "Could not complete the step."), conflict ? Severity.Warning : Severity.Error);

        if (conflict)
        {
            _asking = null;
            await LoadAsync();
        }
    }
}
