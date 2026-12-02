using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>Named AcademicRegistry operation for student-facing contexts: a roster student and the offerings they are actively enrolled on.</summary>
public sealed record GetStudentEnrollmentsQuery(Guid StudentId) : IRequest<AppResponse<StudentEnrollments>>, ICachableRequest
{
    public string CacheGroup => "academic-registry";
    public string Discriminator => "student-enrollments:" + StudentId.ToString("N");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
