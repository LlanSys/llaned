using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Revokes a copy from the Review pages: the user's own, or anyone's for review.manage-all.</summary>
public sealed record RevokeOfflineCheckoutCommand(ReviewActor Actor, Guid CheckoutId, RevokeOfflineRequest Request)
    : IRequest<AppResponse<OfflineCheckoutResponse>>, INoCacheInvalidation;
