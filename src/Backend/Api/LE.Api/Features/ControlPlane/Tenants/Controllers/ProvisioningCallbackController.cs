using LE.SharedKernel.Features.ControlPlane;
using System;
using System.Threading.Tasks;
using LE.Application.Features.ControlPlane.Tenants.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using LE.Api.Common.Authorization;
using LE.Api.Features.ControlPlane.Tenants.Dtos;
using Asp.Versioning;

namespace LE.Api.Features.ControlPlane.Tenants.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/controlplane/webhooks/provisioning-completed")]
public class ProvisioningCallbackController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProvisioningCallbackController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("{tenantId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [RequirePermission(PlatformPermissions.ManageTenantLifecycle)]
    public async Task<IActionResult> CompleteProvisioning(
        [FromRoute] Guid tenantId,
        [FromBody] CompleteTenantProvisioningRequest request)
    {
        var command = new CompleteTenantProvisioningCommand(
            tenantId,
            request.DatabaseConnectionString,
            request.ApplicationInsightsKey,
            request.OperationId,
            request.Succeeded,
            request.DatabaseProvider,
            request.ClientOrigin);

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}
