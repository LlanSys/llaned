using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Intake.Common;
using LE.Application.Features.Intake.Scripts;
using LE.SharedKernel.Features.Intake;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Intake.Scripts.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/intake/scripts")]
[ApiController]
[Authorize]
[RequireModule(IntakeAccess.ModuleKey, IntakeAccess.BatchesPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IntakeScriptsController(ISender sender) : BaseController
{
    [HttpGet("{id:guid}")]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetScriptQuery(IntakeClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/reprocess")]
    [RequirePermission(IntakeAccess.Resolve)]
    public async Task<IActionResult> Reprocess(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReprocessScriptCommand(IntakeClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/pages/{page:int}/image")]
    [RequirePermission(IntakeAccess.View)]
    public async Task<IActionResult> PageImage(Guid id, int page, CancellationToken ct)
    {
        var result = await sender.Send(new GetScriptPageImageQuery(IntakeClaims.Actor(User), id, page), ct).ConfigureAwait(false);
        return HandleResponse(result, onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, response.Data.ContentType, response.Data.FileName);
        });
    }
}
