using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.ControlPlane.Billing.Controllers;

[ApiController, ApiVersion("1.0"), Authorize]
[Route("api/v{version:apiVersion}/control-plane/billing/history")]
public sealed class BillingHistoryController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> List([FromQuery] Guid? accountId, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBillingChangesQuery(BillingAccess.SeesMargins(User), accountId, page, pageSize), ct).ConfigureAwait(false));
    }
}
