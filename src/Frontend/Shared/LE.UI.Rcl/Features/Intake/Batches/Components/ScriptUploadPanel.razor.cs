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

            try
            {
                // Read the whole file from the browser first, then send it. Streaming the browser file straight into the
                // API request stalls: the request makes its own browser call (the sign-in token) before it reads the
                // file, and the browser file stream times out waiting.
                using var buffer = new MemoryStream((int)row.File.Size);

                await using (var stream = row.File.OpenReadStream(IntakeUi.MaxUploadBytes))
                {
                    await stream.CopyToAsync(buffer);
                }

                buffer.Position = 0;
                var response = await Client.UploadScriptAsync(BatchId, buffer, row.File.Name, registrationNumber);
                row.State = response.IsSuccess ? "Uploaded" : "Failed";
                row.Message = response.IsSuccess ? null : response.Message ?? "The script could not be uploaded.";
                uploaded += response.IsSuccess ? 1 : 0;
            }
            catch (Exception exception) when (exception is TimeoutException or IOException or InvalidOperationException or OperationCanceledException)
            {
                // The browser stopped sending the file (a hidden or throttled tab, a dropped connection). Fail this file
                // and keep the page alive so it can be retried, instead of crashing the circuit.
                row.State = "Failed";
                row.Message = "The browser stopped sending this file. Keep the page open and visible, then try again.";
            }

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
