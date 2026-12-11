using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.UI.Blazor.Client.Features.Review.Offline;

/// <summary>
/// The offline marking endpoints, reached through the web host's /marking/api forwarder so the browser needs no direct
/// route or CORS rule to the API. Device calls send the device token and the workspace.
/// </summary>
internal sealed class OfflineDeviceApi(HttpClient http)
{
    public const string Unreachable = "The server could not be reached. Your changes are kept on this device.";
    private const string Root = "marking/api/";
    private const string TenantHeader = "X-Tenant-Id";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<AppResponse<ExchangeOfflineCodeResponse>> ExchangeAsync(Guid tenantId, ExchangeOfflineCodeRequest request)
    {
        return SendAsync<ExchangeOfflineCodeResponse>(HttpMethod.Post, "devices/exchange", tenantId, null, request, CancellationToken.None);
    }

    /// <summary>Tells the server that five wrong PINs deleted this device's copies. The wipe report key is the only proof.</summary>
    public Task<AppResponse<OfflineWipeReportResponse>> ReportWipeAsync(Guid tenantId, string wipeKey)
    {
        return SendAsync<OfflineWipeReportResponse>(HttpMethod.Post, "wipes", tenantId, null, new OfflineWipeReportRequest { WipeKey = wipeKey },
            CancellationToken.None);
    }

    public Task<AppResponse<OfflineBundleResponse>> BundleAsync(Guid tenantId, string token, Guid checkoutId, CancellationToken ct)
    {
        return SendAsync<OfflineBundleResponse>(HttpMethod.Get, $"checkouts/{checkoutId:D}/bundle", tenantId, token, null, ct);
    }

    public Task<AppResponse<OfflineSyncResponse>> SyncAsync(Guid tenantId, string token, OfflineSyncRequest request)
    {
        return SendAsync<OfflineSyncResponse>(HttpMethod.Post, "sync", tenantId, token, request, CancellationToken.None);
    }

    public Task<AppResponse<OfflineCheckoutStateResponse>> ReturnAsync(Guid tenantId, string token, Guid checkoutId)
    {
        return SendAsync<OfflineCheckoutStateResponse>(HttpMethod.Post, $"checkouts/{checkoutId:D}/return", tenantId, token, null, CancellationToken.None);
    }

    public async Task<byte[]?> PageAsync(Guid tenantId, string token, Guid checkoutId, Guid scriptId, int page, CancellationToken ct)
    {
        using var message = Create(HttpMethod.Get, $"checkouts/{checkoutId:D}/scripts/{scriptId:D}/pages/{page}/image", tenantId, token, null);

        try
        {
            using var response = await http.SendAsync(message, ct).ConfigureAwait(false);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false) : null;
        }
        catch (HttpRequestException)
        {
            // A page that did not arrive is tried again at the next sync.
            return null;
        }
    }

    private async Task<AppResponse<T>> SendAsync<T>(HttpMethod method, string path, Guid tenantId, string? token, object? body, CancellationToken ct)
    {
        using var message = Create(method, path, tenantId, token, body);

        try
        {
            using var response = await http.SendAsync(message, ct).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                var envelope = await response.Content.ReadFromJsonAsync<AppResponse<T>>(Json, ct).ConfigureAwait(false);
                return envelope is { Data: not null } ? envelope : AppResponses.Failure<T>(AppError.DependencyUnavailable("The server sent an empty reply."));
            }

            return await FailureAsync<T>(response, ct).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            return AppResponses.Failure<T>(AppError.DependencyUnavailable(Unreachable));
        }
        catch (JsonException)
        {
            return AppResponses.Failure<T>(AppError.DependencyUnavailable("The server sent a reply this app cannot read."));
        }
    }

    private HttpRequestMessage Create(HttpMethod method, string path, Guid tenantId, string? token, object? body)
    {
        var message = new HttpRequestMessage(method, Root + path)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json)
        };

        message.Headers.TryAddWithoutValidation(TenantHeader, tenantId.ToString("D"));

        // As the online app does: the API checks the workspace against the address the app was opened on.
        if (http.BaseAddress is { } address && FrontendOrigin.TryNormalize(address.GetLeftPart(UriPartial.Authority), out var origin))
        {
            message.Headers.TryAddWithoutValidation(FrontendOrigin.HeaderName, origin);
        }

        if (token is not null)
        {
            message.Headers.Authorization = new AuthenticationHeaderValue(OfflineMarking.DeviceScheme, token);
        }

        return message;
    }

    /// <summary>The API's problem details, reduced to one sentence for the lecturer.</summary>
    private static async Task<AppResponse<T>> FailureAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var message = Problem(text) ?? "The server refused the request.";

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => AppResponses.Failure<T>(AppError.Unauthorized(message)),
            HttpStatusCode.Forbidden => AppResponses.Failure<T>(AppError.Forbidden(message)),
            HttpStatusCode.NotFound => AppResponses.NotFound<T>(message),
            HttpStatusCode.Conflict => AppResponses.Failure<T>(new AppError(ErrorType.Conflict, "CONFLICT", message)),
            HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError => AppResponses.Failure<T>(AppError.DependencyUnavailable(
                response.StatusCode == HttpStatusCode.TooManyRequests ? "Too many tries. Wait a minute and try again." : Unreachable)),
            _ => AppResponses.Failure<T>(message)
        };
    }

    private static string? Problem(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0)
                    {
                        return field.Value[0].GetString();
                    }
                }
            }

            foreach (var name in new[] { "detail", "message", "title" })
            {
                if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
        }
        catch (JsonException)
        {
            // Not problem details: the generic message stands.
        }

        return null;
    }
}
