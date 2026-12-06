using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Grading;

/// <summary>Named Intake read for Grading: the scripts in a batch that students uploaded late, so run and script pages can say so.</summary>
public sealed record GetLateScriptsForGradingQuery(Guid BatchId) : IRequest<AppResponse<IReadOnlyList<Guid>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Late scripts arrive through intake jobs and gate grading, so reads stay live.";
}
