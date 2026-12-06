using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Runs on offerings the actor lectures (Lead or Assistant), or every run with grading.manage-all.</summary>
public sealed record GetMyGradingRunsQuery(GradingActor Actor, string? Status) : IRequest<AppResponse<IReadOnlyList<GradingRunSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.";
}
