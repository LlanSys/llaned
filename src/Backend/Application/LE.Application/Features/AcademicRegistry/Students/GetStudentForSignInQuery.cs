using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>
/// Named AcademicRegistry operation for student sign-in: the roster student with this registration number, read
/// live. Not found when no such student exists. Callers must not reveal the outcome to the person signing in.
/// </summary>
public sealed record GetStudentForSignInQuery(string RegistrationNumber) : IRequest<AppResponse<StudentSignInRecord>>, ICachableRequest
{
    public string CacheGroup => "academic-registry";
    public string Discriminator => "student-sign-in:" + CacheKeys.Discriminator(new { RegistrationNumber });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
