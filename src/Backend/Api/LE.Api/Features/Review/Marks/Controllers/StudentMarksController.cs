using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Intake.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Review.Marks;
using LE.SharedKernel.Features.Submissions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Review.Marks.Controllers;

/// <summary>
/// The student's own released marks. The student is always the signed-in student account (its live student_id claim);
/// other accounts are refused, and unreleased or other students' marks are not found.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/student/marks")]
[ApiController]
[Authorize]
[RequireModule(SubmissionsAccess.ModuleKey, SubmissionsAccess.StudentPage)]
[RequirePermission(SubmissionsAccess.Submit)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentMarksController(ISender sender) : BaseController
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct)
    {
        return AsStudentAsync(async student => HandleResponse(await sender.Send(new GetStudentMarksQuery(student.StudentId), ct).ConfigureAwait(false)));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return AsStudentAsync(async student => HandleResponse(await sender.Send(new GetStudentMarkQuery(student.StudentId, id), ct).ConfigureAwait(false)));
    }

    private async Task<IActionResult> AsStudentAsync(Func<StudentActor, Task<IActionResult>> action)
    {
        var student = StudentClaims.Actor(User);
        return student is null ? Forbid() : await action(student).ConfigureAwait(false);
    }
}
