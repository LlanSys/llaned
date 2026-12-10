using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Blocks a lecturer from offline marking and revokes their current copies.</summary>
public sealed record BlockOfflineMarkingCommand(ReviewActor Actor, OfflineBlockRequest Request)
    : IRequest<AppResponse<OfflineBlockResponse>>, INoCacheInvalidation;
