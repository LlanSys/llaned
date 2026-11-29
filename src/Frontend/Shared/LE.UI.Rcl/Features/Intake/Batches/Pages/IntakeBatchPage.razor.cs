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
