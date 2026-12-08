using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Serves Reporting's named reads.</summary>
internal sealed class ReportingReadHandler(IAcademicRegistryUnitOfWork unit, ISender sender)
    : IRequestHandler<GetOfferingForReportingQuery, AppResponse<OfferingForReporting>>,
        IRequestHandler<GetStaffOfferingsQuery, AppResponse<IReadOnlyList<OfferingAccessResponse>>>,
        IRequestHandler<GetReportingTargetsQuery, AppResponse<ReportingTargets>>
{
    private const int MaxRosterSize = 10_000;

    public async Task<AppResponse<OfferingForReporting>> Handle(GetOfferingForReportingQuery request, CancellationToken cancellationToken)
    {
        var offering = await unit.Offerings.FirstOrDefaultAsync(item => item.Id == request.OfferingId, cancellationToken).ConfigureAwait(false);
        var course = offering is null ? null
            : await unit.Courses.FirstOrDefaultAsync(item => item.Id == offering.CourseId, cancellationToken).ConfigureAwait(false);

        if (course is null)
        {
            return AppResponses.NotFound<OfferingForReporting>("Course offering not found.");
        }

        var department = await unit.Departments.FirstOrDefaultAsync(item => item.Id == course.DepartmentId, cancellationToken).ConfigureAwait(false);
        var faculty = department is null ? null
            : await unit.Faculties.FirstOrDefaultAsync(item => item.Id == department.FacultyId, cancellationToken).ConfigureAwait(false);

        var (entries, _) = await unit.Rosters.GetPageAsync(request.OfferingId, null, EnrollmentStatus.Active, 1, MaxRosterSize, cancellationToken)
            .ConfigureAwait(false);

        var programmeIds = entries.Select(entry => entry.ProgrammeId).OfType<Guid>().Distinct().ToList();
        var programmes = (await unit.Programmes.ListAsync(query => query.Where(item => programmeIds.Contains(item.Id)), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var students = entries.Select(entry =>
        {
            var programme = entry.ProgrammeId is { } id ? programmes.GetValueOrDefault(id) : null;
            return new StudentForReporting(entry.StudentId, entry.RegistrationNumber, entry.FullName, programme?.Id, programme?.Name, programme?.Level.ToString());
        }).ToList();

        return AppResponses.Success(new OfferingForReporting(faculty?.Name ?? string.Empty, department?.Name ?? string.Empty, students));
    }

    public async Task<AppResponse<IReadOnlyList<OfferingAccessResponse>>> Handle(GetStaffOfferingsQuery request, CancellationToken cancellationToken)
    {
        var userId = request.UserId;
        List<Guid> ids;

        if (request.All)
        {
            ids = await unit.Offerings.ListAsync(query => query.Select(item => item.Id), cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var headed = await unit.Departments.ListAsync(query => query.Where(item => item.HeadOfDepartmentUserId == userId).Select(item => item.Id), cancellationToken)
                .ConfigureAwait(false);

            var courses = headed.Count == 0 ? []
                : await unit.Courses.ListAsync(query => query.Where(item => headed.Contains(item.DepartmentId)).Select(item => item.Id), cancellationToken).ConfigureAwait(false);

            ids = await unit.Offerings.ListAsync(query => query
                .Where(item => courses.Contains(item.CourseId) || item.Lecturers.Any(lecturer => lecturer.UserId == userId))
                .Select(item => item.Id), cancellationToken).ConfigureAwait(false);
        }

        return await sender.Send(new GetOfferingAccessQuery(ids, userId), cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppResponse<ReportingTargets>> Handle(GetReportingTargetsQuery request, CancellationToken cancellationToken)
    {
        var courses = await unit.Courses.ListAsync(query => query.OrderBy(item => item.Code).Select(item => new ReportingTarget(item.Id, item.Code, item.Title)),
            cancellationToken).ConfigureAwait(false);

        var programmes = await unit.Programmes.ListAsync(query => query.OrderBy(item => item.Code).Select(item => new ReportingTarget(item.Id, item.Code, item.Name)),
            cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new ReportingTargets(courses, programmes));
    }
}
