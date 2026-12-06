using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>A batch with its scripts and computed checks.</summary>
public sealed record GetBatchQuery(IntakeActor Actor, Guid BatchId) : IRequest<AppResponse<BatchDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Batches are written by background intake jobs and are access-controlled, so reads stay live.";
}
