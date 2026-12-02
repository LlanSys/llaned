using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Moves the deadline and grace period of an open student submission window.</summary>
public sealed record ExtendWindowCommand(IntakeActor Actor, Guid BatchId, ExtendWindowRequest Request)
    : IRequest<AppResponse<BatchDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
