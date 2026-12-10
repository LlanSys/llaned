using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Lets a blocked lecturer mark offline again.</summary>
public sealed record UnblockOfflineMarkingCommand(ReviewActor Actor, string UserId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
