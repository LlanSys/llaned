using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Intake batches ready for grading on offerings the actor may grade.</summary>
public sealed record GetGradableBatchesQuery(GradingActor Actor) : IRequest<AppResponse<IReadOnlyList<GradableBatchResponse>>>, ICachableRequest
{
    public string CacheGroup => GradingCache.Group;
    public string Discriminator => "GetGradableBatchesQuery:" + CacheKeys.Discriminator(new { Actor.ManageAll });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.
    public bool BypassCache => true;
}
