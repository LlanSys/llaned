using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.Application.Features.Grading.Contracts;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>One page image of a graded script, as the model saw it.</summary>
public sealed record GetScriptGradePageQuery(GradingActor Actor, Guid ScriptGradeId, int PageNumber) : IRequest<AppResponse<GradingImageFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Script page images are access-controlled student work and must never be cached.";
}
