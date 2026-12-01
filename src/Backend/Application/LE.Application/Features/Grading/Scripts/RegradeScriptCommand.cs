using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>Grades a script again in the same run. The new grade becomes current; the earlier one stays as history.</summary>
public sealed record RegradeScriptCommand(GradingActor Actor, Guid ScriptGradeId) : IRequest<AppResponse<ScriptGradeSummaryResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => GradingCache.Invalidation;
}
