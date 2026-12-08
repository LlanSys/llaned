using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.Scripts;
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Review.Scripts.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review/scripts")]
[ApiController]
[Authorize]
[RequireModule(ReviewAccess.ModuleKey, ReviewAccess.ReviewPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReviewScriptsController(ISender sender) : BaseController
{
    [HttpGet("{id:guid}")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReviewScriptQuery(ReviewClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/pages/{page:int}/image")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> PageImage(Guid id, int page, CancellationToken ct)
    {
        var result = await sender.Send(new GetReviewScriptPageQuery(ReviewClaims.Actor(User), id, page), ct).ConfigureAwait(false);
        return HandleResponse(result, onSuccess: response =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(response.Data!.Content, response.Data.ContentType, response.Data.FileName);
        });
    }

    [HttpPut("{id:guid}/answers/{answerId:guid}")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> SaveAnswer(Guid id, Guid answerId, [FromBody] SaveAnswerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveAnswerCommand(ReviewClaims.Actor(User), id, answerId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveScriptCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Reopen(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReopenScriptCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/use-new-grade")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> UseNewGrade(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UseNewGradeCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }
}
