using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.Offline;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LE.Api.Features.Review.Offline.Controllers;

/// <summary>Offline copies from the online Review pages, with the signed-in session. Device calls use <see cref="OfflineDeviceController"/>.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/review/offline")]
[ApiController]
[Authorize]
[RequireModule(ReviewAccess.ModuleKey, ReviewAccess.ReviewPage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OfflineCheckoutsController(ISender sender) : BaseController
{
    private const string SupportGrantClaim = "support_grant_id";

    [HttpPost("checkouts")]
    [RequirePermission(ReviewAccess.Mark)]
    public async Task<IActionResult> TakeOffline([FromBody] TakeOfflineRequest request, CancellationToken ct)
    {
        var support = User.HasClaim(claim => claim.Type == SupportGrantClaim);
        return HandleResponse(await sender.Send(new TakeBatchOfflineCommand(ReviewClaims.Actor(User), support, request), ct).ConfigureAwait(false));
    }

    [HttpGet("checkouts")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> List([FromQuery] Guid? batchId, [FromQuery] bool current, CancellationToken ct,
        [FromQuery] bool mine = false, [FromQuery] int page = 1, [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await sender.Send(new GetOfflineCheckoutsQuery(ReviewClaims.Actor(User), batchId, current, mine, page, pageSize), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("checkouts/{id:guid}/revoke")]
    [RequirePermission(ReviewAccess.View)]
    public async Task<IActionResult> Revoke(Guid id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RevokeOfflineRequest? request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeOfflineCheckoutCommand(ReviewClaims.Actor(User), id, request ?? new RevokeOfflineRequest()), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("blocks")]
    [RequirePermission(ReviewAccess.ManageAll)]
    public async Task<IActionResult> Blocks(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetOfflineBlocksQuery(), ct).ConfigureAwait(false));
    }

    [HttpPost("blocks")]
    [RequirePermission(ReviewAccess.ManageAll)]
    public async Task<IActionResult> Block([FromBody] OfflineBlockRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new BlockOfflineMarkingCommand(ReviewClaims.Actor(User), request), ct).ConfigureAwait(false));
    }

    [HttpDelete("blocks/{userId}")]
    [RequirePermission(ReviewAccess.ManageAll)]
    public async Task<IActionResult> Unblock(string userId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UnblockOfflineMarkingCommand(ReviewClaims.Actor(User), userId), ct).ConfigureAwait(false));
    }
}
