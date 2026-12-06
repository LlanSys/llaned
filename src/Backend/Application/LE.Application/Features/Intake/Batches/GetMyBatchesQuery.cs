using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Batches on offerings the actor lectures (Lead or Assistant), or every batch with intake.manage-all.</summary>
public sealed record GetMyBatchesQuery(IntakeActor Actor, string? Status) : IRequest<AppResponse<IReadOnlyList<BatchSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Batches are written by background intake jobs and filtered by offering roles, so reads stay live.";
}
