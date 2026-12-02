using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Assessment.Booklets;

/// <summary>
/// Named Assessment operation for student submissions: one student's QR answer booklet for a published exam, when the
/// student is on the offering's active roster. The caller has already decided the student may have it.
/// </summary>
public sealed record GetBookletForStudentQuery(Guid ExamId, Guid StudentId) : IRequest<AppResponse<BookletFile>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => $"student-booklet:{ExamId:N}:{StudentId:N}";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
