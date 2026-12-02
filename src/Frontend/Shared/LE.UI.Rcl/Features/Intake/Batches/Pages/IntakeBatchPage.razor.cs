using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using LE.UI.Rcl.Features.Intake.Exceptions.Components;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Batches.Pages;

public partial class IntakeBatchPage
{
    private BatchDetailResponse? _batch;
    private ExceptionList? _exceptions;
    private bool _uploading;
    private bool _busy;
    private bool _extending;
    private DateTime? _extendOn;
    private TimeSpan? _extendAt;
    private int _extendGrace;

    [Parameter]
    public Guid BatchId
    {
        get; set;
    }

    [Inject]
    private IIntakeClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    private bool IsWindow => _batch?.Summary.Source == "StudentSubmission";

    protected override Task OnParametersSetAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var response = await Client.GetBatchAsync(BatchId);

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data;

            if (_exceptions is not null)
            {
                await _exceptions.LoadAsync();
            }
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the batch.", Severity.Warning);
        }
    }

    private async Task SubmitAsync()
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Submit Batch",
            "Submitting closes uploads for this batch. Scripts already uploaded continue processing.", yesText: "Submit", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        _busy = true;
        var response = await Client.SubmitBatchAsync(BatchId);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Batch submitted." : "Could not submit the batch."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data;
            _uploading = false;
        }
    }

    private string WindowCountdown()
    {
        var summary = _batch?.Summary;

        if (summary is null || summary.Status != "Open" || summary.DueAt is not { } due)
        {
            return string.Empty;
        }

        var now = Clock.GetUtcNow();
        var closes = due.AddMinutes(summary.GraceMinutes);
        return now < due ? $"Due in {Remaining(due - now)}."
            : now < closes ? $"Past the deadline; late uploads close in {Remaining(closes - now)}."
            : "Past the deadline and grace period; the window closes within a minute.";
    }

    private static string Remaining(TimeSpan left)
    {
        return left.TotalDays >= 1 ? $"{(int)left.TotalDays} days {left.Hours} h"
            : left.TotalHours >= 1 ? $"{(int)left.TotalHours} h {left.Minutes} min"
            : $"{Math.Max(1, (int)Math.Ceiling(left.TotalMinutes))} min";
    }

    private void BeginExtend()
    {
        if (_batch?.Summary.DueAt is not { } due)
        {
            return;
        }

        var local = Presentation.ToWorkspaceTime(due);
        _extendOn = local.Date;
        _extendAt = local.TimeOfDay;
        _extendGrace = _batch.Summary.GraceMinutes;
        _extending = true;
    }

    private async Task ExtendAsync()
    {
        if (_extendOn is not { } date)
        {
            Snackbar.Add("Enter the new deadline.", Severity.Warning);
            return;
        }

        _busy = true;
        var response = await Client.ExtendWindowAsync(BatchId, new ExtendWindowRequest
        {
            DueAt = Presentation.FromWorkspaceTime(date.Date + (_extendAt ?? TimeSpan.Zero)),
            GraceMinutes = _extendGrace
        });

        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Deadline updated." : "Could not update the deadline."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data;
            _extending = false;
        }
    }

    private async Task CloseWindowAsync()
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Close And Grade Now",
            "Students can no longer upload. Grading starts once every submitted script is ready.", yesText: "Close Window", cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        _busy = true;
        var response = await Client.CloseWindowAsync(BatchId);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Window closed." : "Could not close the window."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            _batch = response.Data;
            _uploading = false;
            _extending = false;
        }
    }

    private async Task DeleteAsync(ScriptSummaryResponse script)
    {
        var confirmed = await Dialogs.ShowMessageBoxAsync("Remove Script", $"Remove {script.FileName} from this batch?", yesText: "Remove",
            cancelText: "Cancel");

        if (confirmed != true)
        {
            return;
        }

        _busy = true;
        var response = await Client.DeleteScriptAsync(BatchId, script.Id);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Script removed." : "Could not remove the script."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            await LoadAsync();
        }
    }
}
