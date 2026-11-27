using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Departments.Entities;
using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Students.ReadModels;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;

namespace LE.Application.Features.AcademicRegistry.Common;

internal static class AcademicRegistryMapping
{
    public static FacultyResponse ToResponse(this Faculty faculty)
    {
        return new FacultyResponse(faculty.Id, faculty.Code, faculty.Name);
    }

    public static DepartmentResponse ToResponse(this Department department)
    {
        return new DepartmentResponse(department.Id, department.FacultyId, department.Code, department.Name,
            department.HeadOfDepartmentUserId);
    }

    public static ProgrammeResponse ToResponse(this Programme programme)
    {
        return new ProgrammeResponse(programme.Id, programme.DepartmentId, programme.Code, programme.Name,
            programme.Level.ToString(), programme.DurationTerms);
    }

    public static CourseResponse ToResponse(this Course course)
    {
        return new CourseResponse(course.Id, course.DepartmentId, course.Code, course.Title, course.CreditHours);
    }

    public static TermResponse ToResponse(this AcademicTerm term)
    {
        return new TermResponse(term.Id, term.Name, term.Kind.ToString(), term.StartsOn, term.EndsOn, term.Status.ToString());
    }

    public static RosterEntryResponse ToResponse(this RosterEntry entry)
    {
        return new RosterEntryResponse(entry.EnrollmentId, entry.StudentId, entry.RegistrationNumber, entry.FullName,
            entry.Email, entry.Status.ToString(), entry.EnrolledAt);
    }
}
