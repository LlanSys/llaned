using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>A script with its pages, matched student, answers and exceptions.</summary>
public sealed record GetScriptQuery(IntakeActor Actor, Guid ScriptId) : IRequest<AppResponse<ScriptDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Scripts are written by background intake jobs and are access-controlled student work.";
}
