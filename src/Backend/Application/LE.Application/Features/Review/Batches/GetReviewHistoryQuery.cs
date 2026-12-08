using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Batches;

/// <summary>A page of a batch review's history, newest first.</summary>
public sealed record GetReviewHistoryQuery(ReviewActor Actor, Guid BatchReviewId, int Page, int PageSize)
    : IRequest<AppResponse<ReviewHistoryResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The history must show what was done moments ago.";
}
