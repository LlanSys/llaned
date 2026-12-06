using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>Named AcademicRegistry operation for student-facing contexts: a roster student and the offerings they are actively enrolled on.</summary>
public sealed record GetStudentEnrollmentsQuery(Guid StudentId) : IRequest<AppResponse<StudentEnrollments>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Enrolment decides which exams a student may take, so it must reflect changes immediately.";
}
