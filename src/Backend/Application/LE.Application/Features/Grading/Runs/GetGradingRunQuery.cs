using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>A run with its current script grades, mark distribution, review counts and usage.</summary>
public sealed record GetGradingRunQuery(GradingActor Actor, Guid RunId) : IRequest<AppResponse<GradingRunDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.";
}
