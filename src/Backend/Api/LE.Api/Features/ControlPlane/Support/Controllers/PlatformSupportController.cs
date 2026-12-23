using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Support;
using LE.SharedKernel.Features.ControlPlane.Support;
namespace LE.Api.Features.ControlPlane.Support.Controllers;

[ApiController, ApiVersion("1.0"), Authorize]
[Route("api/v{version:apiVersion}/control-plane/support")]
public sealed class PlatformSupportController(ISender sender) : BaseController
{
    [HttpGet("{id:guid}/audit")]
    [RequirePermission(PlatformPermissions.ViewSupport)]
    public async Task<IActionResult> Audit(Guid id, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetSupportAuditQuery(id, true, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpGet]
    [RequirePermission(PlatformPermissions.ViewSupport)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetSupportGrantsQuery(true, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(PlatformPermissions.ManageSupport)]
    public async Task<IActionResult> CreateRequest(SupportRequest request, CancellationToken ct) => HandleResponse(await sender.Send(new SupportCommand("request", null, request), ct).ConfigureAwait(false));
    [HttpPost("{id:guid}/enter")]
    [RequirePermission(PlatformPermissions.ManageSupport)]
    public async Task<IActionResult> Enter(Guid id, CancellationToken ct) => HandleResponse(await sender.Send(new SupportCommand("enter", id, null), ct).ConfigureAwait(false));
    [HttpPost("{id:guid}/revoke")]
    [RequirePermission(PlatformPermissions.ManageSupport)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct) => HandleResponse(await sender.Send(new SupportCommand("revoke", id, null), ct).ConfigureAwait(false));
}
