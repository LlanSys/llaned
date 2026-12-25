using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Intake.Common;
using LE.Api.Features.Intake.Students.Dtos;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Students;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Submissions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LE.Api.Features.Intake.Students.Controllers;

/// <summary>
/// The student's own submission windows. The student is always the signed-in student account (its live student_id
/// claim); other accounts are refused and windows on other offerings are not found.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/student/windows")]
[ApiController]
[Authorize]
[RequireModule(SubmissionsAccess.ModuleKey, SubmissionsAccess.StudentPage)]
[RequirePermission(SubmissionsAccess.Submit)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentWindowsController(ISender sender) : BaseController
{
    private const long UploadLimit = IntakeOptions.DefaultMaxFileBytes + 1_048_576;

    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return AsStudentAsync(async student => HandleResponse(await sender.Send(new GetStudentWindowsQuery(student, page, pageSize), ct)
            .ConfigureAwait(false)));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return AsStudentAsync(async student => HandleResponse(await sender.Send(new GetStudentWindowQuery(student, id), ct).ConfigureAwait(false)));
    }

    [HttpGet("{id:guid}/receipt")]
    public Task<IActionResult> Receipt(Guid id, CancellationToken ct)
    {
        return AsStudentAsync(async student => HandleResponse(await sender.Send(new GetStudentReceiptQuery(student, id), ct).ConfigureAwait(false)));
    }

    [HttpGet("{id:guid}/booklet")]
    public Task<IActionResult> Booklet(Guid id, CancellationToken ct)
    {
        return AsStudentAsync(async student =>
        {
            var result = await sender.Send(new GetWindowBookletQuery(student, id), ct).ConfigureAwait(false);
            return HandleResponse(result, onSuccess: response =>
            {
                Response.Headers.XContentTypeOptions = "nosniff";
                return File(response.Data!.Content, "application/pdf", response.Data.FileName);
            });
        });
    }

    [HttpPost("{id:guid}/script")]
    [EnableRateLimiting("FileUploadPolicy")]
    [RequestSizeLimit(UploadLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
    public Task<IActionResult> Upload(Guid id, [FromForm] StudentScriptUploadForm form, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        return AsStudentAsync(async student =>
        {
            using var content = form.File.OpenReadStream();
            return HandleResponse(await sender.Send(new SubmitStudentScriptCommand(student, id, form.File.FileName, form.File.Length, content), ct)
                .ConfigureAwait(false));
        });
    }

    private async Task<IActionResult> AsStudentAsync(Func<StudentActor, Task<IActionResult>> action)
    {
        var student = StudentClaims.Actor(User);
        return student is null ? Forbid() : await action(student).ConfigureAwait(false);
    }
}
