using Asp.Versioning;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Offline.Authentication;
using LE.Application.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LE.Api.Features.Review.Offline.Controllers;

/// <summary>
/// The offline marking app's endpoints. They accept only a device token (<see cref="OfflineDeviceAuthentication"/>), never a
/// bearer session, and every call rechecks the lecturer's live access before anything is read or written.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review/offline")]
[ApiController]
[Authorize(Policy = OfflineDeviceAuthentication.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OfflineDeviceController(ISender sender) : BaseController
{
    [HttpPost("devices/exchange")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> Exchange([FromBody] ExchangeOfflineCodeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ExchangeOfflineCodeCommand(request), ct).ConfigureAwait(false));
    }

    /// <summary>Five wrong PINs deleted everything on a device. Anonymous: the wipe report key is the proof, and it can only end that device's copies.</summary>
    [HttpPost("wipes")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ReportWipe([FromBody] OfflineWipeReportRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReportOfflineWipeCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("checkouts/{id:guid}/bundle")]
    public async Task<IActionResult> Bundle(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetOfflineBundleQuery(OfflineDeviceClaims.Device(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("checkouts/{id:guid}/scripts/{scriptId:guid}/pages/{page:int}/image")]
    public async Task<IActionResult> PageImage(Guid id, Guid scriptId, int page, CancellationToken ct)
    {
        var result = await sender.Send(new GetOfflinePageQuery(OfflineDeviceClaims.Device(User), id, scriptId, page), ct).ConfigureAwait(false);
        return HandleResponse(result, onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, response.Data.ContentType, response.Data.FileName);
        });
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync([FromBody] OfflineSyncRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SyncOfflineCommand(OfflineDeviceClaims.Device(User), request), ct).ConfigureAwait(false));
    }

    [HttpPost("checkouts/{id:guid}/return")]
    public async Task<IActionResult> Return(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReturnOfflineCheckoutCommand(OfflineDeviceClaims.Device(User), id), ct).ConfigureAwait(false));
    }
}
