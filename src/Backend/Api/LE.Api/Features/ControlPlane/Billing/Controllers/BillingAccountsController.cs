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
[Route("api/v{version:apiVersion}/control-plane/billing/accounts")]
public sealed class BillingAccountsController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBillingAccountsQuery(search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBillingAccountQuery(id), ct).ConfigureAwait(false));
    }

    [HttpGet("workspace-options"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> WorkspaceOptions([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBillingWorkspaceOptionsQuery(search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost, RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> Add(SaveBillingAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveBillingAccountCommand(null, request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> Save(Guid id, SaveBillingAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveBillingAccountCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/workspaces"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AddWorkspace(Guid id, LinkBillingWorkspaceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new LinkBillingWorkspaceCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/workspaces/{linkId:guid}/end"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> EndWorkspace(Guid id, Guid linkId, EndBillingWorkspaceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new EndBillingWorkspaceCommand(id, linkId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/workspaces/{linkId:guid}/remove"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> RemoveWorkspace(Guid id, Guid linkId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RemoveBillingWorkspaceCommand(id, linkId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/plans"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AssignPlan(Guid id, AssignAccountPlanRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AssignAccountPlanCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/plans/{accountPlanId:guid}/remove"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> RemovePlan(Guid id, Guid accountPlanId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RemoveAccountPlanCommand(id, accountPlanId, request), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/periods"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Periods(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBillingPeriodsQuery(id, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/periods/{periodId:guid}/calculation"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Calculation(Guid id, Guid periodId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetInvoiceCalculationQuery(id, periodId), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/periods"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AddTerm(Guid id, SaveBillingTermRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveBillingTermCommand(id, null, request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}/periods/{periodId:guid}"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> SaveTerm(Guid id, Guid periodId, SaveBillingTermRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveBillingTermCommand(id, periodId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/periods/{periodId:guid}/remove"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> RemoveTerm(Guid id, Guid periodId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RemoveBillingTermCommand(id, periodId, request), ct).ConfigureAwait(false));
    }
}
