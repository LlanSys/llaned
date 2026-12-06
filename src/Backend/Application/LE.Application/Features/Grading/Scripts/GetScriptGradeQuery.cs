using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>One script grade with its answers, criterion scores, reasons, page references and audit.</summary>
public sealed record GetScriptGradeQuery(GradingActor Actor, Guid ScriptGradeId) : IRequest<AppResponse<ScriptGradeDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Grades are access-controlled and written by background grading, so reads stay live.";
}
