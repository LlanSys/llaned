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
[Route("api/v{version:apiVersion}/control-plane/billing/payments")]
public sealed class BillingPaymentsController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] Guid? accountId, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetPaymentsQuery(search, accountId, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost, RequirePermission(PlatformPermissions.RecordPayments)]
    public async Task<IActionResult> Record(RecordPaymentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordPaymentCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/reverse"), RequirePermission(PlatformPermissions.RecordPayments)]
    public async Task<IActionResult> Reverse(Guid id, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReversePaymentCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("use-credit/{invoiceId:guid}"), RequirePermission(PlatformPermissions.RecordPayments)]
    public async Task<IActionResult> UseCredit(Guid invoiceId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UseCreditCommand(invoiceId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("release/{invoiceId:guid}"), RequirePermission(PlatformPermissions.RecordPayments)]
    public async Task<IActionResult> Release(Guid invoiceId, BillingReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReleasePaymentsCommand(invoiceId, request), ct).ConfigureAwait(false));
    }

    [HttpGet("balance/{accountId:guid}"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> Balance(Guid accountId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAccountBalanceQuery(accountId), ct).ConfigureAwait(false));
    }

    /// <summary>A statement as it would be sent now. Nothing is stored or emailed.</summary>
    [HttpGet("statements/{accountId:guid}/preview"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> PreviewStatement(Guid accountId, [FromQuery] DateOnly startsOn, [FromQuery] DateOnly endsOn, CancellationToken ct)
    {
        return Pdf(await sender.Send(new GetStatementPdfQuery(accountId, startsOn, endsOn), ct).ConfigureAwait(false));
    }

    [HttpGet("statements/{accountId:guid}/{statementId:guid}"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> SentStatement(Guid accountId, Guid statementId, CancellationToken ct)
    {
        return Pdf(await sender.Send(new GetSentStatementPdfQuery(accountId, statementId), ct).ConfigureAwait(false));
    }

    [HttpPost("statements/{accountId:guid}"), RequirePermission(PlatformPermissions.RecordPayments)]
    public async Task<IActionResult> SendStatement(Guid accountId, SendStatementRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SendStatementCommand(accountId, request), ct).ConfigureAwait(false));
    }

    private IActionResult Pdf(AppResponse<InvoicePdfResponse> response)
    {
        return HandleResponse(response, onSuccess: found =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(found.Data!.Content, "application/pdf", found.Data.FileName);
        });
    }
}
