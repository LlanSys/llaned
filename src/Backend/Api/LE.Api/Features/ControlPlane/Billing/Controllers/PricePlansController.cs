using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.ControlPlane.Billing.Controllers;

[ApiController, ApiVersion("1.0"), Authorize]
[Route("api/v{version:apiVersion}/control-plane/billing/plans")]
public sealed class PricePlansController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetPricePlansQuery(BillingAccess.SeesMargins(User), search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost, RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> Add(CreatePricePlanRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreatePricePlanCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/versions"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> Publish(Guid id, PublishPricePlanVersionRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PublishPricePlanVersionCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/retire"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> Retire(Guid id, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RetirePricePlanCommand(id, request), ct).ConfigureAwait(false));
    }
}
