using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Reporting.Common;
using LE.Application.Features.Reporting.Marksheets;
using LE.Application.Features.Reporting.Reports;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Reporting.Reports.Controllers;

/// <summary>Consolidated marksheets and transcripts, for users who may see every course.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reporting/reports")]
[ApiController]
[Authorize]
[RequireModule(ReportingAccess.ModuleKey, ReportingAccess.MarksheetsPage)]
[RequirePermission(ReportingAccess.View)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(ISender sender) : BaseController
{
    [HttpGet("choices")]
    public async Task<IActionResult> Choices(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReportChoicesQuery(ReportingClaims.Actor(User)), ct).ConfigureAwait(false));
    }

    [HttpGet("students")]
    [RequirePermission(ReportingAccess.ManageAll)]
    public async Task<IActionResult> Students([FromQuery] string? search, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new FindReportStudentsQuery(ReportingClaims.Actor(User), search), ct).ConfigureAwait(false));
    }

    [HttpGet("consolidated/{programmeId:guid}/{termId:guid}/{format:regex(^(pdf|xlsx)$)}")]
    [RequirePermission(ReportingAccess.ManageAll)]
    public async Task<IActionResult> Consolidated(Guid programmeId, Guid termId, string format, CancellationToken ct)
    {
        return Result(await sender.Send(new GetConsolidatedMarksheetQuery(ReportingClaims.Actor(User), programmeId, termId,
            Enum.Parse<MarksheetFileFormat>(format, ignoreCase: true)), ct).ConfigureAwait(false));
    }

    [HttpGet("transcripts/{studentId:guid}")]
    [RequirePermission(ReportingAccess.ManageAll)]
    public async Task<IActionResult> Transcript(Guid studentId, [FromQuery] bool gradesOnly, CancellationToken ct)
    {
        return Result(await sender.Send(new GetTranscriptQuery(ReportingClaims.Actor(User), studentId, gradesOnly), ct).ConfigureAwait(false));
    }

    private IActionResult Result(AppResponse<MarksheetFile> response)
    {
        return response is { IsSuccess: true, Data: { } file } ? File(file.Content, file.ContentType, file.FileName) : HandleResponse(response);
    }
}
