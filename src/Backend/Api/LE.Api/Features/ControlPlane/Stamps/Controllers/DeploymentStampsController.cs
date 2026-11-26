using LE.SharedKernel.Features.ControlPlane;
using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Stamps.Commands;
using LE.Application.Features.ControlPlane.Stamps.Queries;
using LE.SharedKernel.Features.ControlPlane.Stamps.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.ControlPlane.Stamps.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/control-plane/stamps")]
[ApiController]
[Authorize]
public sealed class DeploymentStampsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(PlatformPermissions.ViewStamps)]
    public async Task<IActionResult> GetAllDeploymentStamps()
        => HandleResponse(await sender.Send(new GetAllDeploymentStampsQuery()).ConfigureAwait(false));

    [HttpGet("{id:guid}")]
    [RequirePermission(PlatformPermissions.ViewStamps)]
    public async Task<IActionResult> GetDeploymentStampById(Guid id)
        => HandleResponse(await sender.Send(new GetDeploymentStampByIdQuery(id)).ConfigureAwait(false));

    [HttpPost]
    [RequirePermission(PlatformPermissions.ManageStamps)]
    public async Task<IActionResult> CreateDeploymentStamp(CreateDeploymentStampRequest request)
        => HandleResponse(await sender.Send(new CreateDeploymentStampCommand(request)).ConfigureAwait(false));

    [HttpPut("{id:guid}")]
    [RequirePermission(PlatformPermissions.ManageStamps)]
    public async Task<IActionResult> UpdateDeploymentStamp(Guid id, UpdateDeploymentStampRequest request)
        => HandleResponse(await sender.Send(new UpdateDeploymentStampCommand(id, request)).ConfigureAwait(false));
}
