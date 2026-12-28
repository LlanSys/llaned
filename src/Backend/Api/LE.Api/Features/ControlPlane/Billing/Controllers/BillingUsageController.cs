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
[Route("api/v{version:apiVersion}/control-plane/billing/usage")]
public sealed class BillingUsageController(ISender sender) : BaseController
{
    [HttpGet("costs"), RequirePermission(PlatformPermissions.ViewBillingMargins)]
    public async Task<IActionResult> Costs([FromQuery] DateOnly? month, [FromQuery] bool needsAttention, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetUsageCostsQuery(month, needsAttention, search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("costs/{id:guid}/correct"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> CorrectCost(Guid id, CorrectUsageCostRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CorrectUsageCostCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("scripts"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Scripts([FromQuery] DateOnly? month, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBillableScriptsQuery(month, search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/reverse"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> ReverseScript(Guid id, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReverseBillableScriptCommand(id, request), ct).ConfigureAwait(false));
    }
}
