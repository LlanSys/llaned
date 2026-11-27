using Asp.Versioning;
using LE.Api.Common.Authorization;
using System.Security.Claims;
using System.Text;
using LE.Api.Common.Controllers;
using LE.Api.Features.AcademicRegistry.Rosters.Dtos;
using LE.Application.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LE.Api.Features.AcademicRegistry.Rosters.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/offerings/{offeringId:guid}/roster")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.RostersPage)]
public sealed class RostersController(ISender sender) : BaseController
{
    // The 2 MB file plus multipart framing.
    private const long RosterUploadLimit = 2_162_688;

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

    [HttpPost("import")]
    [EnableRateLimiting("FileUploadPolicy")]
    [RequestSizeLimit(RosterUploadLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = RosterUploadLimit)]
    [RequirePermission(AcademicRegistryAccess.ImportRosters)]
    public async Task<IActionResult> Import(Guid offeringId, [FromForm] RosterImportForm form, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");

        using var content = form.File.OpenReadStream();
        return HandleResponse(await sender.Send(new ImportRosterCommand(offeringId, content, form.File.FileName, form.File.Length, actorId), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("~/api/v{version:apiVersion}/academic-registry/roster-template")]
    [RequirePermission(AcademicRegistryAccess.ViewRosters)]
    public IActionResult Template()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(RosterCsvFormat.Template)).ToArray();
        return File(bytes, RosterCsvFormat.ContentType, RosterCsvFormat.TemplateFileName);
    }
}
