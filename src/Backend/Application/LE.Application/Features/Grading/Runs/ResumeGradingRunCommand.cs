using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Resumes a run the cost guard paused, for example after the limit was raised.</summary>
public sealed record ResumeGradingRunCommand(GradingActor Actor, Guid RunId) : IRequest<AppResponse<GradingRunDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => GradingCache.Invalidation;
}
