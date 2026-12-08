using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.Reporting.Settings;
using LE.SharedKernel.Features.Reporting;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Reporting.Settings.Controllers;

/// <summary>The workspace's CAT weights and grade scales.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reporting/settings")]
[ApiController]
[Authorize]
[RequireModule(ReportingAccess.ModuleKey, ReportingAccess.SettingsPage)]
[RequirePermission(ReportingAccess.Settings)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportingSettingsController(ISender sender) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReportingSettingsQuery(), ct).ConfigureAwait(false));
    }

    [HttpPut("weights")]
    public async Task<IActionResult> SaveWeighting([FromBody] SaveWeightingRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveWeightingCommand(request), ct).ConfigureAwait(false));
    }

    [HttpDelete("weights/{id:guid}")]
    public async Task<IActionResult> RemoveWeighting(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RemoveWeightingCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPut("scales")]
    public async Task<IActionResult> SaveScale([FromBody] SaveGradeScaleRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveGradeScaleCommand(request), ct).ConfigureAwait(false));
    }

    [HttpDelete("scales/{id:guid}")]
    public async Task<IActionResult> RemoveScale(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RemoveGradeScaleCommand(id), ct).ConfigureAwait(false));
    }
}
