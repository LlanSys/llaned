using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using LE.UI.Rcl.Features.Submissions.Common;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace LE.UI.Rcl.Features.Submissions.Windows.Components;

/// <summary>
/// One-file upload for a student. Like the staff upload panel, the browser file is read into memory first and then
/// sent: streaming it straight into the API request stalls while the request fetches the sign-in token.
/// </summary>
public partial class StudentUploadPanel
{
    private IBrowserFile? _file;
    private string? _message;
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public Guid WindowId
    {
        get; set;
    }

    /// <summary>True when the student already has an upload that counts; the button then reads Replace.</summary>
    [Parameter]
    public bool Replacing
    {
        get; set;
    }

    [Parameter]
    public EventCallback<StudentReceiptResponse> Uploaded
    {
        get; set;
    }

    [Inject]
    private IStudentSubmissionsClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private void OnFileSelected(InputFileChangeEventArgs args)
    {
        _message = null;
        _file = args.File;

        if (_file.Size > SubmissionsUi.MaxUploadBytes)
        {
            _message = "The file is larger than the upload limit. Scan at a lower resolution and try again.";
            _file = null;
        }
    }

    private async Task UploadAsync()
    {
        if (_file is null)
        {
            return;
        }

        _busy = true;
        _message = null;

        try
        {
            using var buffer = new MemoryStream((int)_file.Size);

            await using (var stream = _file.OpenReadStream(SubmissionsUi.MaxUploadBytes))
            {
                await stream.CopyToAsync(buffer);
            }

            buffer.Position = 0;
            var response = await Client.UploadScriptAsync(WindowId, buffer, _file.Name);

            if (response.IsSuccess && response.Data is not null)
            {
                Snackbar.Add(response.Message ?? "Script uploaded.", response.Data.IsLate ? Severity.Warning : Severity.Success);
                _file = null;
                await Uploaded.InvokeAsync(response.Data);
            }
            else
            {
                _message = response.Message ?? "Your script could not be uploaded. Try again.";
            }
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or InvalidOperationException or OperationCanceledException)
        {
            // The browser stopped sending the file (a hidden tab or a dropped connection); keep the page usable.
            _message = "The browser stopped sending your file. Keep this page open and visible, then try again.";
        }
        finally
        {
            _busy = false;
        }
    }
}
