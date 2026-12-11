using System.Text.RegularExpressions;
using LE.SharedKernel.Features.ControlPlane.Tenants;
using LE.SharedKernel.Features.Review.Offline;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Review.Offline;

/// <summary>
/// Passes the offline marking app's device calls (/marking/api/...) to the API's offline endpoints, so the browser reaches
/// them on its own origin: no CORS rule and no public API address are needed, and the service worker can tell API calls
/// from app files. Only the device endpoints are reachable, and only the device token, workspace and frontend origin are
/// passed on: never cookies or a bearer session. The API checks everything.
/// </summary>
internal static partial class OfflineMarkingApiForwarder
{
    public const string ClientName = "OfflineMarkingApi";

    /// <summary>500 changes with full comments fit well within this.</summary>
    private const long MaxRequestBytes = 4 * 1024 * 1024;

    public static IEndpointRouteBuilder MapOfflineMarkingApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/marking/api/{**path}", [HttpMethods.Get, HttpMethods.Post], ForwardAsync)
            .AllowAnonymous()
            .DisableAntiforgery();

        return endpoints;
    }

    [GeneratedRegex(
        @"^(devices/exchange|wipes|sync|checkouts/[0-9a-fA-F-]{36}/(bundle|return)|checkouts/[0-9a-fA-F-]{36}/scripts/[0-9a-fA-F-]{36}/pages/[0-9]{1,4}/image)$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DevicePath();

    private static async Task ForwardAsync(HttpContext context, string? path, IHttpClientFactory clients, IOptions<BackendApiSettings> options)
    {
        var settings = options.Value;
        var request = context.Request;
        var response = context.Response;
        response.Headers.CacheControl = "no-store";

        // The app reads these statuses itself. The site's status code pages would re-run an empty 404 or 502 as the
        // not-found page, which refuses a JSON POST with 400, and the app would then report a refusal, not an outage.
        if (context.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
        {
            statusCodePages.Enabled = false;
        }

        if (string.IsNullOrEmpty(path) || !DevicePath().IsMatch(path))
        {
            response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = MaxRequestBytes;
        }

        var target = EndpointFormatter.Format(settings.Endpoints.Review.Root, settings.Version).TrimEnd('/') + "/offline/" + path;
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), target);

        if (HttpMethods.IsPost(request.Method))
        {
            message.Content = new StreamContent(request.Body);

            if (request.ContentType is { } contentType)
            {
                message.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
            }
        }

        // Only a device token: a bearer session or cookie never travels this way.
        if (request.Headers.Authorization.ToString() is { } authorization
            && authorization.StartsWith(OfflineMarking.DeviceScheme + " ", StringComparison.Ordinal))
        {
            message.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        Copy(request, message, settings.TenantHeaderName);
        Copy(request, message, FrontendOrigin.HeaderName);

        try
        {
            using var answer = await clients.CreateClient(ClientName)
                .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted).ConfigureAwait(false);

            response.StatusCode = (int)answer.StatusCode;
            response.Headers.XContentTypeOptions = "nosniff";

            if (answer.Content.Headers.ContentType is { } type)
            {
                response.ContentType = type.ToString();
            }

            if (answer.Headers.RetryAfter is { } retry)
            {
                response.Headers.RetryAfter = retry.ToString();
            }

            await answer.Content.CopyToAsync(response.Body, context.RequestAborted).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            // The app keeps its changes and says the server could not be reached.
            response.StatusCode = StatusCodes.Status502BadGateway;
        }
        catch (TaskCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            response.StatusCode = StatusCodes.Status504GatewayTimeout;
        }
    }

    private static void Copy(HttpRequest request, HttpRequestMessage message, string header)
    {
        if (request.Headers.TryGetValue(header, out var values) && values.Count == 1)
        {
            message.Headers.TryAddWithoutValidation(header, values.ToString());
        }
    }
}
