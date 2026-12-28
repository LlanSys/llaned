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
[Route("api/v{version:apiVersion}/control-plane/billing/margins")]
public sealed class BillingMarginsController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBillingMargins)]
    public async Task<IActionResult> Report([FromQuery] DateOnly? month, [FromQuery] string currency = "KES", [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetMarginReportQuery(month, currency, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("monthly-costs"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> RecordMonthlyCost(RecordMonthlyCostRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordMonthlyCostCommand(request), ct).ConfigureAwait(false));
    }
}
