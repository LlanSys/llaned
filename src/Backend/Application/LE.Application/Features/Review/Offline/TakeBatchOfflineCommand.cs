using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// Takes a batch offline from the signed-in online session. IsSupportSession is true for a vendor's support proxy, which
/// may not create copies that outlive the support grant.
/// </summary>
public sealed record TakeBatchOfflineCommand(ReviewActor Actor, bool IsSupportSession, TakeOfflineRequest Request)
    : IRequest<AppResponse<TakeOfflineResponse>>, INoCacheInvalidation;
