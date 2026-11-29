using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Batches on offerings the actor lectures (Lead or Assistant), or every batch with intake.manage-all.</summary>
public sealed record GetMyBatchesQuery(IntakeActor Actor, string? Status) : IRequest<AppResponse<IReadOnlyList<BatchSummaryResponse>>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetMyBatchesQuery:" + CacheKeys.Discriminator(new { Actor.ManageAll, Status });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
