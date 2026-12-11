using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>A page image of a script in an offline copy, after the same live checks as the bundle.</summary>
public sealed record GetOfflinePageQuery(OfflineDeviceActor Device, Guid CheckoutId, Guid ScriptReviewId, int PageNumber)
    : IRequest<AppResponse<GradingImageFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Page images are access-controlled student work.";
}
