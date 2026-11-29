using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Closes uploads. The batch then follows its scripts to ReadyForGrading or NeedsAttention.</summary>
public sealed record SubmitBatchCommand(IntakeActor Actor, Guid BatchId) : IRequest<AppResponse<BatchDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
