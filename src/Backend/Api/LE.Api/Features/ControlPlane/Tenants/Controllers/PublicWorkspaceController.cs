using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Tenants.Queries;
namespace LE.Api.Features.ControlPlane.Tenants.Controllers;

[ApiController, ApiVersion("1.0"), AllowAnonymous]
[Route("api/v{version:apiVersion}/workspaces")]
public sealed class PublicWorkspaceController(ISender sender) : BaseController
{
    // Public routing metadata only. Credentials and every protected operation remain tenant scoped.
    [HttpGet("resolve"), EnableRateLimiting("WorkspaceDiscoveryPolicy")]
    public async Task<IActionResult> Resolve([FromQuery] string? identifier, [FromQuery] Guid? tenantId, CancellationToken cancellationToken)
    {
        return HandleResponse(await sender.Send(new ResolveWorkspaceQuery(identifier, tenantId), cancellationToken).ConfigureAwait(false));
    }
}
