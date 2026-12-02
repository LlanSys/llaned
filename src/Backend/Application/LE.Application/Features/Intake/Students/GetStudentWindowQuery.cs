using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>One of the student's windows with the receipt that counts and their upload history. Other windows are not found.</summary>
public sealed record GetStudentWindowQuery(StudentActor Actor, Guid BatchId) : IRequest<AppResponse<StudentWindowDetailResponse>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetStudentWindowQuery:" + CacheKeys.Discriminator(new { Actor.StudentId, BatchId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
