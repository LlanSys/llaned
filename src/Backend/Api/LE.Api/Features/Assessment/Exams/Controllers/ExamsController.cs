using System.Security.Claims;
using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.Assessment.Common;
using LE.Application.Features.Assessment.Exams;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Assessment.Exams.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/assessment/exams")]
[ApiController]
[Authorize]
[RequireModule(AssessmentAccess.ModuleKey, AssessmentAccess.ExamsPage)]
public sealed class ExamsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AssessmentAccess.View)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? status = null, [FromQuery] Guid? offeringId = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetMyExamsQuery(Actor(), status, offeringId, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(AssessmentAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetExamQuery(Actor(), id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/scheme/history")]
    [RequirePermission(AssessmentAccess.View)]
    public async Task<IActionResult> SchemeHistory(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSchemeHistoryQuery(Actor(), id), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(AssessmentAccess.Author)]
    public async Task<IActionResult> Create([FromBody] ExamRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateExamCommand(Actor(), request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> Update(Guid id, [FromBody] ExamRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.UpdateDetails, Details: request), ct);
    }

    [HttpPost("{id:guid}/sections")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> AddSection(Guid id, [FromBody] SectionRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.AddSection, Section: request), ct);
    }

    [HttpPut("{id:guid}/sections/{sectionId:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> UpdateSection(Guid id, Guid sectionId, [FromBody] SectionRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.UpdateSection, sectionId, Section: request), ct);
    }

    [HttpDelete("{id:guid}/sections/{sectionId:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> DeleteSection(Guid id, Guid sectionId, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.DeleteSection, sectionId), ct);
    }

    [HttpPost("{id:guid}/sections/{sectionId:guid}/questions")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> AddQuestion(Guid id, Guid sectionId, [FromBody] QuestionRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.AddQuestion, sectionId, Question: request), ct);
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> UpdateQuestion(Guid id, Guid questionId, [FromBody] QuestionRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.UpdateQuestion, questionId, Question: request), ct);
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> DeleteQuestion(Guid id, Guid questionId, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.DeleteQuestion, questionId), ct);
    }

    [HttpPut("{id:guid}/scheme")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> SaveScheme(Guid id, [FromBody] SchemeRequest request, CancellationToken ct)
    {
        return ChangeAsync(new ChangeExamCommand(Actor(), id, ExamChangeKind.SaveScheme, Scheme: request), ct);
    }

    [HttpPost("{id:guid}/scheme/revisions")]
    [RequirePermission(AssessmentAccess.Publish)]
    public async Task<IActionResult> ReviseScheme(Guid id, [FromBody] ReviseSchemeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviseSchemeCommand(Actor(), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/submit")]
    [RequirePermission(AssessmentAccess.Author)]
    public Task<IActionResult> Submit(Guid id, [FromBody] ExamWorkflowRequest? request, CancellationToken ct)
    {
        return WorkflowAsync(id, ExamWorkflowAction.Submit, request, ct);
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(AssessmentAccess.Moderate)]
    public Task<IActionResult> Approve(Guid id, [FromBody] ExamWorkflowRequest? request, CancellationToken ct)
    {
        return WorkflowAsync(id, ExamWorkflowAction.Approve, request, ct);
    }

    [HttpPost("{id:guid}/request-changes")]
    [RequirePermission(AssessmentAccess.Moderate)]
    public Task<IActionResult> RequestChanges(Guid id, [FromBody] ExamWorkflowRequest? request, CancellationToken ct)
    {
        return WorkflowAsync(id, ExamWorkflowAction.RequestChanges, request, ct);
    }

    [HttpPost("{id:guid}/publish")]
    [RequirePermission(AssessmentAccess.Publish)]
    public Task<IActionResult> Publish(Guid id, [FromBody] ExamWorkflowRequest? request, CancellationToken ct)
    {
        return WorkflowAsync(id, ExamWorkflowAction.Publish, request, ct);
    }

    [HttpPost("{id:guid}/archive")]
    [RequirePermission(AssessmentAccess.Publish)]
    public Task<IActionResult> Archive(Guid id, [FromBody] ExamWorkflowRequest? request, CancellationToken ct)
    {
        return WorkflowAsync(id, ExamWorkflowAction.Archive, request, ct);
    }

    private async Task<IActionResult> ChangeAsync(ChangeExamCommand command, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(command, ct).ConfigureAwait(false));
    }

    private async Task<IActionResult> WorkflowAsync(Guid id, ExamWorkflowAction action, ExamWorkflowRequest? request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ExamWorkflowCommand(Actor(), id, action, request?.Comment), ct).ConfigureAwait(false));
    }

    private AssessmentActor Actor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");
        var manageAll = User.FindAll("permission").Any(claim => string.Equals(claim.Value, AssessmentAccess.ManageAll, StringComparison.OrdinalIgnoreCase));
        return new AssessmentActor(userId, manageAll);
    }
}
