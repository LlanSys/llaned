using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Reporting.Common;
using LE.Application.Features.Reporting.Marksheets;
using LE.SharedKernel.Features.Reporting;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Reporting.Marksheets.Controllers;

/// <summary>Course results, issued marksheets and their files. The person is always the signed-in user.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reporting/marksheets")]
[ApiController]
[Authorize]
[RequireModule(ReportingAccess.ModuleKey, ReportingAccess.MarksheetsPage)]
[RequirePermission(ReportingAccess.View)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MarksheetsController(ISender sender) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetMarksheetsQuery(ReportingClaims.Actor(User)), ct).ConfigureAwait(false));
    }

    [HttpGet("{offeringId:guid}")]
    public async Task<IActionResult> Get(Guid offeringId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetMarksheetQuery(ReportingClaims.Actor(User), offeringId), ct).ConfigureAwait(false));
    }

    /// <summary>Format is pdf, xlsx or csv. Without an issue number the file shows the current draft.</summary>
    [HttpGet("{offeringId:guid}/files/{format:regex(^(pdf|xlsx|csv)$)}")]
    public async Task<IActionResult> File(Guid offeringId, string format, [FromQuery] int? issue, CancellationToken ct)
    {
        var query = new GetMarksheetFileQuery(ReportingClaims.Actor(User), offeringId, Enum.Parse<MarksheetFileFormat>(format, ignoreCase: true), issue);
        var response = await sender.Send(query, ct).ConfigureAwait(false);
        return response is { IsSuccess: true, Data: { } file } ? File(file.Content, file.ContentType, file.FileName) : HandleResponse(response);
    }

    /// <summary>The latest issued marksheets of the chosen offerings, in one ZIP.</summary>
    [HttpGet("files/{format:regex(^(pdf|xlsx|csv)$)}")]
    public async Task<IActionResult> Zip(string format, [FromQuery(Name = "offering")] IReadOnlyList<Guid> offerings, CancellationToken ct)
    {
        var query = new GetMarksheetZipQuery(ReportingClaims.Actor(User), offerings, Enum.Parse<MarksheetFileFormat>(format, ignoreCase: true));
        var response = await sender.Send(query, ct).ConfigureAwait(false);
        return response is { IsSuccess: true, Data: { } file } ? File(file.Content, file.ContentType, file.FileName) : HandleResponse(response);
    }

    [HttpPost("{offeringId:guid}/issue")]
    [RequirePermission(ReportingAccess.Issue)]
    public async Task<IActionResult> Issue(Guid offeringId, [FromBody] IssueMarksheetRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new IssueMarksheetCommand(ReportingClaims.Actor(User), offeringId, request), ct).ConfigureAwait(false));
    }

    [HttpPut("{offeringId:guid}/exams/{examId:guid}")]
    [RequirePermission(ReportingAccess.Issue)]
    public async Task<IActionResult> SetExamIncluded(Guid offeringId, Guid examId, [FromBody] SetExamIncludedRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SetExamIncludedCommand(ReportingClaims.Actor(User), offeringId, examId, request), ct).ConfigureAwait(false));
    }
}
