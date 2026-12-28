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
[Route("api/v{version:apiVersion}/control-plane/billing/invoices")]
public sealed class InvoicesController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? state, [FromQuery] Guid? accountId, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetInvoicesQuery(search, state, accountId, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetInvoiceQuery(id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/pdf"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Pdf(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetInvoicePdfQuery(id), ct).ConfigureAwait(false), onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, "application/pdf", response.Data.FileName);
        });
    }

    [HttpPost("for-period/{periodId:guid}"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Create(Guid periodId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateInvoiceCommand(periodId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/recalculate"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Recalculate(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecalculateInvoiceCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/approve"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Approve(Guid id, ApproveInvoiceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveInvoiceCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/discard"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Discard(Guid id, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardInvoiceCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/issue"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Issue(Guid id, IssueInvoiceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new IssueInvoiceCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/credit"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Credit(Guid id, CreditInvoiceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreditInvoiceCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/send"), RequirePermission(PlatformPermissions.IssueInvoices)]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SendInvoiceCommand(id), ct).ConfigureAwait(false));
    }
}
