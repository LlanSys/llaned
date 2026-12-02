using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>Open, upcoming and recently closed submission windows on the offerings the student is actively enrolled on.</summary>
public sealed record GetStudentWindowsQuery(StudentActor Actor) : IRequest<AppResponse<IReadOnlyList<StudentWindowResponse>>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetStudentWindowsQuery:" + CacheKeys.Discriminator(new { Actor.StudentId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Deadlines move with the clock and uploads are processed in the background, so reads stay live.
    public bool BypassCache => true;
}
