using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Grading.Common;
using LE.Application.Features.Grading.Scripts;
using LE.SharedKernel.Features.Grading;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Grading.Scripts.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/grading/scripts")]
[ApiController]
[Authorize]
[RequireModule(GradingAccess.ModuleKey, GradingAccess.RunsPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GradingScriptsController(ISender sender) : BaseController
{
    [HttpGet("{id:guid}")]
    [RequirePermission(GradingAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetScriptGradeQuery(GradingClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("history/{scriptId:guid}")]
    [RequirePermission(GradingAccess.View)]
    public async Task<IActionResult> History(Guid scriptId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetScriptGradeHistoryQuery(GradingClaims.Actor(User), scriptId), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/regrade")]
    [RequirePermission(GradingAccess.Run)]
    public async Task<IActionResult> Regrade(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RegradeScriptCommand(GradingClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/pages/{page:int}/image")]
    [RequirePermission(GradingAccess.View)]
    public async Task<IActionResult> PageImage(Guid id, int page, CancellationToken ct)
    {
        var result = await sender.Send(new GetScriptGradePageQuery(GradingClaims.Actor(User), id, page), ct).ConfigureAwait(false);
        return HandleResponse(result, onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, response.Data.ContentType, response.Data.FileName);
        });
    }
}
