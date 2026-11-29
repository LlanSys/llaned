using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Published exams the actor can open a batch for.</summary>
public sealed record GetIntakeExamsQuery(IntakeActor Actor) : IRequest<AppResponse<IReadOnlyList<IntakeExamOptionResponse>>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetIntakeExamsQuery:" + CacheKeys.Discriminator(new { Actor.ManageAll });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
