using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

internal sealed class OfferingReadHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<GetOfferingAccessQuery, AppResponse<IReadOnlyList<OfferingAccessResponse>>>,
        IRequestHandler<GetOfferingRosterQuery, AppResponse<IReadOnlyList<RosterStudentResponse>>>,
        IRequestHandler<GetOfferingLecturersQuery, AppResponse<IReadOnlyList<OfferingLecturerResponse>>>
{
    private const int MaxRosterSize = 10_000;

    public async Task<AppResponse<IReadOnlyList<OfferingAccessResponse>>> Handle(
        GetOfferingAccessQuery request,
        CancellationToken cancellationToken)
    {
        var ids = request.OfferingIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return AppResponses.Success<IReadOnlyList<OfferingAccessResponse>>([]);
        }

        var userId = request.UserId ?? string.Empty;
        var offerings = await unit.Offerings.ListAsync(query => query.Where(item => ids.Contains(item.Id)).Select(item => new
        {
            item.Id,
            item.CourseId,
            item.TermId,
            item.GroupCode,
            item.Status,
            Role = item.Lecturers.Where(lecturer => lecturer.UserId == userId).Select(lecturer => (object?)lecturer.Role).FirstOrDefault()
        }), cancellationToken).ConfigureAwait(false);

        var courseIds = offerings.Select(item => item.CourseId).Distinct().ToList();
        var termIds = offerings.Select(item => item.TermId).Distinct().ToList();
        var courses = (await unit.Courses.ListAsync(query => query.Where(item => courseIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Code, item.Title, item.DepartmentId }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var departmentIds = courses.Values.Select(item => item.DepartmentId).Distinct().ToList();
        var headed = (await unit.Departments.ListAsync(query => query
            .Where(item => departmentIds.Contains(item.Id) && item.HeadOfDepartmentUserId == userId)
            .Select(item => item.Id), cancellationToken).ConfigureAwait(false)).ToHashSet();

        var terms = (await unit.Terms.ListAsync(query => query.Where(item => termIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Name }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        IReadOnlyList<OfferingAccessResponse> result = offerings
            .Where(item => courses.ContainsKey(item.CourseId))
            .Select(item =>
            {
                var course = courses[item.CourseId];
                return new OfferingAccessResponse(item.Id, item.CourseId, course.Code, course.Title, item.TermId,
                    terms.TryGetValue(item.TermId, out var term) ? term.Name : string.Empty, item.GroupCode, item.Status.ToString(),
                    string.IsNullOrEmpty(userId) ? null : item.Role?.ToString(), !string.IsNullOrEmpty(userId) && headed.Contains(course.DepartmentId));
            })
            .ToList();

        return AppResponses.Success(result);
    }

    public async Task<AppResponse<IReadOnlyList<RosterStudentResponse>>> Handle(
        GetOfferingRosterQuery request,
        CancellationToken cancellationToken)
    {
        var (items, _) = await unit.Rosters.GetPageAsync(request.OfferingId, null, EnrollmentStatus.Active, 1, MaxRosterSize, cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<RosterStudentResponse> students = items
            .Select(item => new RosterStudentResponse(item.StudentId, item.RegistrationNumber, item.FullName))
            .ToList();

        return AppResponses.Success(students);
    }

    public async Task<AppResponse<IReadOnlyList<OfferingLecturerResponse>>> Handle(GetOfferingLecturersQuery request, CancellationToken cancellationToken)
    {
        var lecturers = await unit.Offerings.ListAsync(query => query.Where(item => item.Id == request.OfferingId).SelectMany(item => item.Lecturers)
            .Select(lecturer => new { lecturer.UserId, lecturer.Role, lecturer.CreatedAt }), cancellationToken).ConfigureAwait(false);

        IReadOnlyList<OfferingLecturerResponse> result = lecturers.OrderBy(lecturer => lecturer.Role).ThenBy(lecturer => lecturer.CreatedAt)
            .Select(lecturer => new OfferingLecturerResponse(lecturer.UserId, lecturer.Role.ToString(), lecturer.CreatedAt)).ToList();

        return AppResponses.Success(result);
    }
}
