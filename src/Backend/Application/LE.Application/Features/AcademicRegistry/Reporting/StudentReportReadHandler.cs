using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Serves Reporting's reads for consolidated marksheets and transcripts.</summary>
internal sealed class StudentReportReadHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<GetReportChoicesForReportingQuery, AppResponse<ReportChoicesForReporting>>,
        IRequestHandler<GetProgrammeTermForReportingQuery, AppResponse<ProgrammeTermForReporting>>,
        IRequestHandler<GetStudentRecordForReportingQuery, AppResponse<StudentRecordForReporting>>,
        IRequestHandler<FindStudentsForReportingQuery, AppResponse<IReadOnlyList<StudentForReporting>>>
{
    public async Task<AppResponse<ReportChoicesForReporting>> Handle(GetReportChoicesForReportingQuery request, CancellationToken cancellationToken)
    {
        var programmes = await unit.Programmes.ListAsync(query => query.OrderBy(item => item.Code).Select(item => new ReportingTarget(item.Id, item.Code, item.Name)),
            cancellationToken).ConfigureAwait(false);

        var terms = await unit.Terms.ListAsync(query => query.OrderByDescending(item => item.StartsOn).Select(item => new ReportingTerm(item.Id, item.Name)),
            cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new ReportChoicesForReporting(programmes, terms));
    }

    public async Task<AppResponse<ProgrammeTermForReporting>> Handle(GetProgrammeTermForReportingQuery request, CancellationToken cancellationToken)
    {
        var programme = await unit.Programmes.FirstOrDefaultAsync(item => item.Id == request.ProgrammeId, cancellationToken).ConfigureAwait(false);
        var term = await unit.Terms.FirstOrDefaultAsync(item => item.Id == request.TermId, cancellationToken).ConfigureAwait(false);

        if (programme is null || term is null)
        {
            return AppResponses.NotFound<ProgrammeTermForReporting>("Programme or term not found.");
        }

        var department = await unit.Departments.FirstOrDefaultAsync(item => item.Id == programme.DepartmentId, cancellationToken).ConfigureAwait(false);
        var faculty = department is null ? null
            : await unit.Faculties.FirstOrDefaultAsync(item => item.Id == department.FacultyId, cancellationToken).ConfigureAwait(false);

        var offerings = await unit.Offerings.ListAsync(query => query.Where(item => item.TermId == term.Id).Select(item => new { item.Id, item.CourseId }), cancellationToken)
            .ConfigureAwait(false);

        var offeringIds = offerings.Select(item => item.Id).ToList();
        var courseIds = offerings.Select(item => item.CourseId).Distinct().ToList();
        var courses = (await unit.Courses.ListAsync(query => query.Where(item => courseIds.Contains(item.Id)), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var students = await unit.Students.ListAsync(query => query.Where(item => item.ProgrammeId == programme.Id), cancellationToken).ConfigureAwait(false);
        var studentIds = students.Select(item => item.Id).ToList();
        var enrollments = await unit.Enrollments.ListAsync(query => query
            .Where(item => item.Status == EnrollmentStatus.Active && offeringIds.Contains(item.OfferingId) && studentIds.Contains(item.StudentId))
            .Select(item => new EnrollmentForReporting(item.OfferingId, item.StudentId)), cancellationToken).ConfigureAwait(false);

        var level = programme.Level.ToString();
        return AppResponses.Success(new ProgrammeTermForReporting(faculty?.Name ?? string.Empty, department?.Name ?? string.Empty, programme.Code, programme.Name, term.Name,
            students.Select(item => new StudentForReporting(item.Id, item.RegistrationNumber, item.FullName, programme.Id, programme.Name, level)).ToList(),
            offerings.Where(item => courses.ContainsKey(item.CourseId))
                .Select(item => new TermOfferingForReporting(item.Id, item.CourseId, courses[item.CourseId].Code, courses[item.CourseId].Title)).ToList(),
            enrollments));
    }

    public async Task<AppResponse<StudentRecordForReporting>> Handle(GetStudentRecordForReportingQuery request, CancellationToken cancellationToken)
    {
        var student = await unit.Students.FirstOrDefaultAsync(item => item.Id == request.StudentId, cancellationToken).ConfigureAwait(false);

        if (student is null)
        {
            return AppResponses.NotFound<StudentRecordForReporting>("Student not found.");
        }

        var enrollments = await unit.Enrollments.ListAsync(query => query.Where(item => item.StudentId == student.Id).Select(item => new { item.OfferingId, item.Status }),
            cancellationToken).ConfigureAwait(false);

        var offeringIds = enrollments.Select(item => item.OfferingId).ToList();
        var offeringTerms = (await unit.Offerings.ListAsync(query => query.Where(item => offeringIds.Contains(item.Id)).Select(item => new { item.Id, item.TermId }), cancellationToken)
            .ConfigureAwait(false)).ToDictionary(item => item.Id, item => item.TermId);

        var termIds = offeringTerms.Values.Distinct().ToList();
        var starts = (await unit.Terms.ListAsync(query => query.Where(item => termIds.Contains(item.Id)), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => (DateOnly?)item.StartsOn);

        var programmes = await ProgrammesAsync([student], cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new StudentRecordForReporting(student.RegistrationNumber, student.FullName,
            student.ProgrammeId is { } programmeId ? programmes.GetValueOrDefault(programmeId)?.Name : null,
            enrollments.Select(item => new StudentCourseForReporting(item.OfferingId,
                offeringTerms.TryGetValue(item.OfferingId, out var termId) ? starts.GetValueOrDefault(termId) : null,
                item.Status == EnrollmentStatus.Active)).ToList()));
    }

    public async Task<AppResponse<IReadOnlyList<StudentForReporting>>> Handle(FindStudentsForReportingQuery request, CancellationToken cancellationToken)
    {
        var students = await unit.Rosters.SearchStudentsAsync(request.Search, request.Take, cancellationToken).ConfigureAwait(false);
        var programmes = await ProgrammesAsync(students, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<StudentForReporting> result = students.Select(item =>
        {
            var programme = item.ProgrammeId is { } id ? programmes.GetValueOrDefault(id) : null;
            return new StudentForReporting(item.Id, item.RegistrationNumber, item.FullName, programme?.Id, programme?.Name, programme?.Level.ToString());
        }).ToList();

        return AppResponses.Success(result);
    }

    private async Task<Dictionary<Guid, Programme>> ProgrammesAsync(List<Student> students, CancellationToken cancellationToken)
    {
        var ids = students.Select(item => item.ProgrammeId).OfType<Guid>().Distinct().ToList();
        return (await unit.Programmes.ListAsync(query => query.Where(item => ids.Contains(item.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(item => item.Id);
    }
}
