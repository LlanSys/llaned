using System.Security.Claims;
using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.Assessment.Booklets;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Features.Assessment;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Assessment.Booklets.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/assessment/exams/{examId:guid}/booklets")]
[ApiController]
[Authorize]
[RequireModule(AssessmentAccess.ModuleKey, AssessmentAccess.ExamsPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExamBookletsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> Roster(Guid examId, CancellationToken ct)
    {
        return DownloadAsync(examId, null, ct);
    }

    [HttpGet("students/{studentId:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> Student(Guid examId, Guid studentId, CancellationToken ct)
    {
        return DownloadAsync(examId, studentId, ct);
    }

    private async Task<IActionResult> DownloadAsync(Guid examId, Guid? studentId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("User context is not available.");
        var manageAll = User.FindAll("permission").Any(claim => string.Equals(claim.Value, AssessmentAccess.ManageAll, StringComparison.OrdinalIgnoreCase));
        var result = await sender.Send(new GetExamBookletQuery(new AssessmentActor(userId, manageAll), examId, studentId), ct).ConfigureAwait(false);
        return HandleResponse(result, onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, "application/pdf", response.Data.FileName);
        });
    }
}
