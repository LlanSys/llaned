using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>Every grade a script has had, newest first; only one per scheme version is current.</summary>
public sealed record GetScriptGradeHistoryQuery(GradingActor Actor, Guid ScriptId) : IRequest<AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Grade history is access-controlled and written by background grading, so reads stay live.";
}
