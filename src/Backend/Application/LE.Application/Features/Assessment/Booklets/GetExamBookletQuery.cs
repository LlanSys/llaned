using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Assessment.Booklets;

/// <summary>Booklets for the offering roster, or for one student when StudentId is set.</summary>
public sealed record GetExamBookletQuery(AssessmentActor Actor, Guid ExamId, Guid? StudentId)
    : IRequest<AppResponse<BookletFile>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => $"booklet:{ExamId:N}:{StudentId:N}";
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
