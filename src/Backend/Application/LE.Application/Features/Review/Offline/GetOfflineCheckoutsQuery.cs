using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// Offline copies, newest first: the user's own, or everyone's for review.manage-all. BatchId (review or intake batch id)
/// narrows to one batch; Current leaves out copies that have ended; Mine keeps a review manager to their own copies.
/// </summary>
public sealed record GetOfflineCheckoutsQuery(ReviewActor Actor, Guid? BatchId, bool Current, bool Mine = false, int Page = 1,
    int PageSize = ListPaging.DefaultPageSize) : IRequest<AppResponse<AcademicPage<OfflineCheckoutResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Devices change these copies as they sync.";
}
