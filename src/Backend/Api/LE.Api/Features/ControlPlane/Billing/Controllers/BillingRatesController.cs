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
[Route("api/v{version:apiVersion}/control-plane/billing/rates")]
public sealed class BillingRatesController(ISender sender) : BaseController
{
    [HttpGet("exchange"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> ExchangeRates([FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetExchangeRatesQuery(page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("exchange"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AddExchangeRate(AddExchangeRateRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AddExchangeRateCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("tax"), RequirePermission(PlatformPermissions.ViewBilling)]
    public async Task<IActionResult> TaxRates([FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetTaxRatesQuery(page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("tax"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AddTaxRate(AddTaxRateRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AddTaxRateCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("provider-prices"), RequirePermission(PlatformPermissions.ViewBillingMargins)]
    public async Task<IActionResult> ProviderPrices([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetProviderPricesQuery(search, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("provider-prices"), RequirePermission(PlatformPermissions.ManageBillingPrices)]
    public async Task<IActionResult> AddProviderPrice(AddProviderPriceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AddProviderPriceCommand(request), ct).ConfigureAwait(false));
    }
}
