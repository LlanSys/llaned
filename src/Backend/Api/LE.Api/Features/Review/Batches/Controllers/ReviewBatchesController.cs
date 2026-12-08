using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.Batches;
using LE.SharedKernel.Features.Review;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Review.Batches.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review/batches")]
[ApiController]
[Authorize]
[RequireModule(ReviewAccess.ModuleKey, ReviewAccess.ReviewPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReviewBatchesController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReviewBatchesQuery(ReviewClaims.Actor(User)), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReviewBatchQuery(ReviewClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/history")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> History(Guid id, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        return HandleResponse(await sender.Send(new GetReviewHistoryQuery(ReviewClaims.Actor(User), id, page, pageSize), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/approve-unflagged")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> ApproveUnflagged(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveUnflaggedCommand(ReviewClaims.Actor(User), id), ct).ConfigureAwait(false));
    }
}
