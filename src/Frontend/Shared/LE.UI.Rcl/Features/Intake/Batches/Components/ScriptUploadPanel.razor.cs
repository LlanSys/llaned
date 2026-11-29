using LE.UI.Rcl.Features.Intake.Batches.Services;
using LE.UI.Rcl.Features.Intake.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Batches.Components;

/// <summary>Multi-file script upload with a status per file. Files upload one at a time so each gets its own result.</summary>
public partial class ScriptUploadPanel
{
    private const int MaxFiles = 200;
    private readonly List<ScriptUploadRow> _rows = [];
    private string? _registrationNumber;
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public Guid BatchId
    {
        get; set;
    }

    [Parameter]
    public EventCallback Uploaded
    {
        get; set;
    }

    [Inject]
    private IIntakeClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private double Progress => _rows.Count == 0 ? 0 : 100d * _rows.Count(row => row.State is "Uploaded" or "Failed") / _rows.Count;

    private void OnFilesSelected(InputFileChangeEventArgs args)
    {
        _rows.Clear();

        if (args.FileCount > MaxFiles)
        {
            Snackbar.Add($"Choose at most {MaxFiles} files at a time.", Severity.Warning);
        }

        foreach (var file in args.GetMultipleFiles(MaxFiles))
        {
            var tooLarge = file.Size > IntakeUi.MaxUploadBytes;
            _rows.Add(new ScriptUploadRow(file)
            {
                State = tooLarge ? "Failed" : "Queued",
                Message = tooLarge ? "The file exceeds the upload size limit." : null
            });
        }
    }

    private async Task UploadAsync()
    {
        _busy = true;
        var registrationNumber = _rows.Count == 1 ? _registrationNumber : null;
        var uploaded = 0;

        foreach (var row in _rows.Where(row => row.State == "Queued"))
        {
            row.State = "Uploading";
            StateHasChanged();
            await using var stream = row.File.OpenReadStream(IntakeUi.MaxUploadBytes);
            var response = await Client.UploadScriptAsync(BatchId, stream, row.File.Name, registrationNumber);
            row.State = response.IsSuccess ? "Uploaded" : "Failed";
            row.Message = response.IsSuccess ? null : response.Message ?? "The script could not be uploaded.";
            uploaded += response.IsSuccess ? 1 : 0;
            StateHasChanged();
        }

        _busy = false;
        Snackbar.Add($"{uploaded} script(s) uploaded.", uploaded > 0 ? Severity.Success : Severity.Warning);
        await Uploaded.InvokeAsync();
    }

    private void Clear()
    {
        _rows.Clear();
        _registrationNumber = null;
    }
}
