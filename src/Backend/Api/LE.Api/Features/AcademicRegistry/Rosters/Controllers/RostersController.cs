using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.AcademicRegistry.Rosters.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/offerings/{offeringId:guid}/roster")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.RostersPage)]
public sealed class RostersController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AcademicRegistryAccess.ViewRosters)]
    public async Task<IActionResult> List(Guid offeringId, CancellationToken ct, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        return HandleResponse(await sender.Send(new GetRosterQuery(offeringId, page, pageSize, search, status), ct).ConfigureAwait(false));
    }

    [HttpGet("imports")]
    [RequirePermission(AcademicRegistryAccess.ViewRosters)]
    public async Task<IActionResult> Imports(Guid offeringId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetRosterImportsQuery(offeringId), ct).ConfigureAwait(false));
    }

    [HttpPost("students")]
    [RequirePermission(AcademicRegistryAccess.ImportRosters)]
    public async Task<IActionResult> Enroll(Guid offeringId, [FromBody] EnrollStudentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new EnrollStudentCommand(offeringId, request), ct).ConfigureAwait(false));
    }

    [HttpDelete("students/{studentId:guid}")]
    [RequirePermission(AcademicRegistryAccess.ImportRosters)]
    public async Task<IActionResult> Withdraw(Guid offeringId, Guid studentId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new WithdrawStudentCommand(offeringId, studentId), ct).ConfigureAwait(false));
    }
}
