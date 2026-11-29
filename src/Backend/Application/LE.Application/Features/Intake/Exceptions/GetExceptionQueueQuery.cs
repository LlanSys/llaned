using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Exceptions;

/// <summary>The exception queue for one batch, or across every batch the actor can take scripts for.</summary>
public sealed record GetExceptionQueueQuery(IntakeActor Actor, Guid? BatchId, string? Status) : IRequest<AppResponse<IReadOnlyList<ExceptionQueueItemResponse>>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetExceptionQueueQuery:" + CacheKeys.Discriminator(new { Actor.ManageAll, BatchId, Status });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
