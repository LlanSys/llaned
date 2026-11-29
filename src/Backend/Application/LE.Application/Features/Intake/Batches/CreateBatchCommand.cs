using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Opens a batch for a published exam on an offering the actor can take scripts for.</summary>
public sealed record CreateBatchCommand(IntakeActor Actor, CreateBatchRequest Request) : IRequest<AppResponse<BatchDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
