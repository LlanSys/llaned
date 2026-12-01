using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Queues a manual run (grading or re-grading) for a batch that is ready for grading, at the batch's scheme version.</summary>
public sealed record StartGradingRunCommand(GradingActor Actor, StartGradingRunRequest Request) : IRequest<AppResponse<GradingRunDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => GradingCache.Invalidation;
}
