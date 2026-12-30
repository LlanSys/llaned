using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.JSInterop;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Hands a billing PDF to the browser as a download.</summary>
internal static class BillingPdf
{
    /// <summary>Returns why it failed, or null.</summary>
    public static async Task<string?> DownloadAsync(IBackendApiClient api, IJSRuntime js, string path, string fileName, CancellationToken cancellationToken)
    {
        try
        {
            var result = await api.SendFileAsync($"api/v1/control-plane/billing/{path}", cancellationToken: cancellationToken);

            if (result is not { IsSuccess: true, Data: { } file })
            {
                return UserMessageSanitizer.Normalize(result.Message, "The PDF could not be downloaded.");
            }

            await using var module = await js.InvokeAsync<IJSObjectReference>("import", cancellationToken, "./js/documentDownload.js");
            using var stream = new MemoryStream(file.Content, writable: false);
            using var reference = new DotNetStreamReference(stream);
            await module.InvokeVoidAsync("download", cancellationToken, fileName, file.ContentType, reference);
            return null;
        }
        catch (JSException)
        {
            return "The download could not start. Please try again.";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page was closed during the download.
            return null;
        }
    }
}
