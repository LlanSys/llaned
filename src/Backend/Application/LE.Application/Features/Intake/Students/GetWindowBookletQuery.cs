using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Booklets;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>The signed-in student's own QR answer booklet for a window's exam, only while the window takes uploads.</summary>
public sealed record GetWindowBookletQuery(StudentActor Actor, Guid BatchId) : IRequest<AppResponse<BookletFile>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetWindowBookletQuery:" + CacheKeys.Discriminator(new { Actor.StudentId, BatchId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
