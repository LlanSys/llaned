using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.SecondMarkings;
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.Review.SecondMarkings.Controllers;

/// <summary>Setting up second marking, marking a script a second time and settling the difference. The person is always the signed-in user.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review")]
[ApiController]
[Authorize]
[RequireModule(ReviewAccess.ModuleKey, ReviewAccess.ReviewPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SecondMarkingController(ISender sender) : BaseController
{
    [HttpGet("batches/{id:guid}/second-marking/markers")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Markers(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSecondMarkerCandidatesQuery(ReviewClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPut("batches/{id:guid}/second-marking")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Plan(Guid id, [FromBody] PlanSecondMarkingRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PlanSecondMarkingCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("scripts/{id:guid}/second-marking")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSecondMarkingQuery(ReviewClaims.Actor(User), id), ct).ConfigureAwait(false));
    }

    [HttpPut("scripts/{id:guid}/second-marking/answers/{answerId:guid}")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> SaveMark(Guid id, Guid answerId, [FromBody] SaveSecondMarkRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SaveSecondMarkCommand(ReviewClaims.Actor(User), id, answerId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/second-marking/finish")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Finish(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new FinishSecondMarkingCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/second-marking/propose")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Propose(Guid id, [FromBody] SettleMarksRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ProposeMarksCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/second-marking/accept")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Accept(Guid id, [FromBody] ReviewChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AcceptMarksCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/second-marking/third-marker")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> SendToThirdMarker(Guid id, [FromBody] ReviewCommentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SendToThirdMarkerCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("scripts/{id:guid}/second-marking/decide")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> Decide(Guid id, [FromBody] SettleMarksRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DecideMarksCommand(ReviewClaims.Actor(User), id, request), ct).ConfigureAwait(false));
    }
}
