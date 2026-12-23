using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Staff;
using LE.Application.Features.ControlPlane.Staff.Commands;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Api.Features.ControlPlane.Staff.Controllers;

[ApiController, ApiVersion("1.0"), Authorize]
[Route("api/v{version:apiVersion}/control-plane/staff")]
public sealed class PlatformStaffController(IPlatformStaffService service, ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewPlatformStaff)]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = ListPaging.DefaultPageSize,
        CancellationToken ct = default
    )
    {
        return HandleResponse(await service.ListAsync(search, page, pageSize, ct).ConfigureAwait(false));
    }

    [HttpGet("profiles"), RequirePermission(PlatformPermissions.ViewPlatformStaff)]
    public IActionResult Profiles()
    {
        return HandleResponse(AppResponses.Success(PlatformStaffProfiles.All));
    }

    [HttpGet("{userId}/history"), RequirePermission(PlatformPermissions.ViewPlatformStaff)]
    public async Task<IActionResult> History(string userId, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await service.HistoryAsync(userId, page, pageSize, ct).ConfigureAwait(false));
    }

    [HttpPost, RequirePermission(PlatformPermissions.ManagePlatformStaff)]
    public async Task<IActionResult> Add(CreatePlatformStaffRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreatePlatformStaffCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("{userId}"), RequirePermission(PlatformPermissions.ManagePlatformStaff)]
    public async Task<IActionResult> Save(string userId, UpdatePlatformStaffRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdatePlatformStaffCommand(userId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{userId}/invitation"), RequirePermission(PlatformPermissions.ManagePlatformStaff)]
    public async Task<IActionResult> Invite(string userId, PlatformStaffInvitationRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new InvitePlatformStaffCommand(userId, request), ct).ConfigureAwait(false));
    }
}
