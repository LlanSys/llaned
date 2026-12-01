using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Stops a run that has not finished. Grades already recorded stay; pending scripts are not graded.</summary>
public sealed record CancelGradingRunCommand(GradingActor Actor, Guid RunId) : IRequest<AppResponse<GradingRunDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => GradingCache.Invalidation;
}
