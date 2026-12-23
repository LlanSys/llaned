using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Intake.Common;
using LE.Application.Features.Intake.Exceptions;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Intake.Exceptions.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/intake/exceptions")]
[ApiController]
[Authorize]
[RequireModule(IntakeAccess.ModuleKey, IntakeAccess.BatchesPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IntakeExceptionsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> Queue(CancellationToken ct, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetExceptionQueueQuery(IntakeClaims.Actor(User), null, status, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/resolve")]
    [RequirePermission(IntakeAccess.Resolve)]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveExceptionRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ResolveExceptionCommand(IntakeClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }
}
