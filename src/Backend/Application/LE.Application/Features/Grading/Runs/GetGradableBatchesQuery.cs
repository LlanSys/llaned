using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Intake batches ready for grading on offerings the actor may grade.</summary>
public sealed record GetGradableBatchesQuery(GradingActor Actor) : IRequest<AppResponse<IReadOnlyList<GradableBatchResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and batches change through intake jobs, so reads stay live.";
}
