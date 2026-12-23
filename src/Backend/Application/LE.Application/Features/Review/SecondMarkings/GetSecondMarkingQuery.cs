using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>A script's second marking, without the marks the signed-in user may not see yet.</summary>
public sealed record GetSecondMarkingQuery(ReviewActor Actor, Guid ScriptReviewId) : IRequest<AppResponse<SecondMarkingDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "What each marker may see depends on who they are and on the latest marks.";
}
