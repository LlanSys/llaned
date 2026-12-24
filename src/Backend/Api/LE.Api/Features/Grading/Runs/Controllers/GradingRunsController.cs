using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Grading.Common;
using LE.Application.Features.Grading.Runs;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Grading.Runs.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/grading/runs")]
[ApiController]
[Authorize]
[RequireModule(GradingAccess.ModuleKey, GradingAccess.RunsPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GradingRunsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(GradingAccess.View)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetMyGradingRunsQuery(GradingClaims.Actor(User), status, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("batches")]
    [RequirePermission(GradingAccess.Run)]
    public async Task<IActionResult> Batches(CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetGradableBatchesQuery(GradingClaims.Actor(User), search, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(GradingAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetGradingRunQuery(GradingClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(GradingAccess.Run)]
    public async Task<IActionResult> Start([FromBody] StartGradingRunRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new StartGradingRunCommand(GradingClaims.Actor(User), request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(GradingAccess.Run)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CancelGradingRunCommand(GradingClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/resume")]
    [RequirePermission(GradingAccess.Run)]
    public async Task<IActionResult> Resume(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ResumeGradingRunCommand(GradingClaims.Actor(User), id), ct).ConfigureAwait(false));
    }
}
