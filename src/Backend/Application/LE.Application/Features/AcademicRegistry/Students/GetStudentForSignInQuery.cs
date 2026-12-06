using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>
/// Named AcademicRegistry operation for student sign-in: the roster student with this registration number, read
/// live. Not found when no such student exists. Callers must not reveal the outcome to the person signing in.
/// </summary>
public sealed record GetStudentForSignInQuery(string RegistrationNumber) : IRequest<AppResponse<StudentSignInRecord>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Student sign-in identity is security-sensitive; a deactivated or changed student must not be served from the cache.";
}
