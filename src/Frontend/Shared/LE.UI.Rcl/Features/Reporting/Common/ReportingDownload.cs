using LE.SharedKernel.Dtos.Common;
using Microsoft.JSInterop;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Common;

/// <summary>Saves a reporting file to the user's computer, or says why it could not.</summary>
public static class ReportingDownload
{
    public static async Task SaveAsync(IJSRuntime js, ISnackbar snackbar, AppResponse<FileContentResponse> response, string name)
    {
        if (!response.IsSuccess || response.Data is null)
        {
            snackbar.Add(ReportingUi.Message(response, "The file could not be prepared. Please try again."), Severity.Error);
            return;
        }

        try
        {
            await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/documentDownload.js");
            using var stream = new MemoryStream(response.Data.Content, writable: false);
            using var reference = new DotNetStreamReference(stream);
            await module.InvokeVoidAsync("download", name.Replace('/', '-'), response.Data.ContentType, reference);
        }
        catch (JSException)
        {
            snackbar.Add("The download could not start. Please try again.", Severity.Error);
        }
    }
}
