using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.Moderation;
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Review.Moderation.Controllers;

/// <summary>Submitting, moderating, releasing and reopening a batch. The person is always the signed-in user.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review/batches/{id:guid}")]
[ApiController]
[Authorize]
[RequireModule(ReviewAccess.ModuleKey, ReviewAccess.ReviewPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReviewModerationController(ISender sender) : BaseController
{
    [HttpPost("submit")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Submit(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SubmitBatchCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("sample")]
    [RequirePermission(ReviewAccess.Moderate)]
    public async Task<IActionResult> AddToSample(Guid id, [FromBody] AddToSampleRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AddToSampleCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("verdict")]
    [RequirePermission(ReviewAccess.Moderate)]
    public async Task<IActionResult> Verdict(Guid id, [FromBody] RecordVerdictRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordVerdictCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("accept")]
    [RequirePermission(ReviewAccess.Moderate)]
    public async Task<IActionResult> Accept(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AcceptBatchCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("return")]
    [RequirePermission(ReviewAccess.Moderate)]
    public async Task<IActionResult> Return(Guid id, [FromBody] ReviewCommentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReturnBatchCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("release")]
    [RequirePermission(ReviewAccess.Release)]
    public async Task<IActionResult> Release(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReleaseMarksCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("reopen")]
    [RequirePermission(ReviewAccess.ManageAll)]
    public async Task<IActionResult> Reopen(Guid id, [FromBody] ReviewCommentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReopenBatchCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }
}
