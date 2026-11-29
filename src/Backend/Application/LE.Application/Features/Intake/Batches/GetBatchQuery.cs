using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>A batch with its scripts and computed checks.</summary>
public sealed record GetBatchQuery(IntakeActor Actor, Guid BatchId) : IRequest<AppResponse<BatchDetailResponse>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetBatchQuery:" + CacheKeys.Discriminator(new { BatchId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
