using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Intake.Common;
using LE.Api.Features.Intake.Scripts.Dtos;
using LE.Application.Features.Intake.Batches;
using LE.Application.Features.Intake.Exceptions;
using LE.Application.Features.Intake.Scripts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LE.Api.Features.Intake.Batches.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/intake/batches")]
[ApiController]
[Authorize]
[RequireModule(IntakeAccess.ModuleKey, IntakeAccess.BatchesPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IntakeBatchesController(ISender sender) : BaseController
{
    private const long UploadLimit = IntakeOptions.DefaultMaxFileBytes + 1_048_576;

    [HttpGet]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetMyBatchesQuery(IntakeClaims.Actor(User), status, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("exams")]
    [RequirePermission(IntakeAccess.Upload)]
    public async Task<IActionResult> Exams(CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetIntakeExamsQuery(IntakeClaims.Actor(User), search, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBatchQuery(IntakeClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(IntakeAccess.Upload)]
    public async Task<IActionResult> Create([FromBody] CreateBatchRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateBatchCommand(IntakeClaims.Actor(User), request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/submit")]
    [RequirePermission(IntakeAccess.Upload)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SubmitBatchCommand(IntakeClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/window/extend")]
    [RequirePermission(IntakeAccess.Windows)]
    public async Task<IActionResult> ExtendWindow(Guid id, [FromBody] ExtendWindowRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ExtendWindowCommand(IntakeClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/window/close")]
    [RequirePermission(IntakeAccess.Windows)]
    public async Task<IActionResult> CloseWindow(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CloseWindowCommand(IntakeClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/scripts")]
    [EnableRateLimiting("FileUploadPolicy")]
    [RequestSizeLimit(UploadLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
    [RequirePermission(IntakeAccess.Upload)]
    public async Task<IActionResult> Upload(Guid id, [FromForm] ScriptUploadForm form, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        using var content = form.File.OpenReadStream();
        return HandleResponse(await sender.Send(new UploadScriptCommand(IntakeClaims.Actor(User), id, form.File.FileName, form.File.Length, content,
            form.RegistrationNumber), ct).ConfigureAwait(false));
    }

    [HttpDelete("{id:guid}/scripts/{scriptId:guid}")]
    [RequirePermission(IntakeAccess.Upload)]
    public async Task<IActionResult> DeleteScript(Guid id, Guid scriptId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DeleteScriptCommand(IntakeClaims.Actor(User), id, scriptId), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/exceptions")]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> Exceptions(Guid id, CancellationToken ct, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetExceptionQueueQuery(IntakeClaims.Actor(User), id, status, page, pageSize), ct)
            .ConfigureAwait(false));
    }
}
