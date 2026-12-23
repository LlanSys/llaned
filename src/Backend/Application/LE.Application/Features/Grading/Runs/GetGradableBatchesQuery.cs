using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>
/// One page of the intake batches ready for grading on offerings the actor may grade, matching the search text if any.
/// Batches without a run come first, then the most recently ready.
/// </summary>
public sealed record GetGradableBatchesQuery(GradingActor Actor, string? Search, int Page, int PageSize)
    : IRequest<AppResponse<AcademicPage<GradableBatchResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and batches change through intake jobs, so reads stay live.";
}
