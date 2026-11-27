using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Courses;

internal sealed class CourseHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<CreateCourseCommand, AppResponse<CourseResponse>>,
        IRequestHandler<UpdateCourseCommand, AppResponse<CourseResponse>>,
        IRequestHandler<ArchiveCourseCommand, AppResponse<bool>>,
        IRequestHandler<GetCoursesQuery, AppResponse<AcademicPage<CourseResponse>>>
{
    public Task<AppResponse<CourseResponse>> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var course = Course.Create(body.DepartmentId, body.Code, body.Title, body.CreditHours);
            var problem = await CheckAsync(course.DepartmentId, course.Code, null, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            await unit.Courses.CreateAsync(course, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Course created.", course.ToResponse());
        });
    }

    public Task<AppResponse<CourseResponse>> Handle(UpdateCourseCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var course = await unit.Courses.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (course is null)
            {
                return AppResponses.NotFound<CourseResponse>("Course not found.");
            }

            var body = request.Request;
            var code = AcademicCode.Require(body.Code, "Course code");
            var problem = await CheckAsync(body.DepartmentId, code, course.Id, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            course.Update(body.DepartmentId, code, body.Title, body.CreditHours);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Course updated.", course.ToResponse());
        });
    }

    public async Task<AppResponse<bool>> Handle(ArchiveCourseCommand request, CancellationToken cancellationToken)
    {
        var course = await unit.Courses.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

        if (course is null)
        {
            return AppResponses.NotFound<bool>("Course not found.");
        }

        if (await unit.Offerings.AnyAsync(item => item.CourseId == course.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("This course has offerings and cannot be archived.");
        }

        await unit.Courses.SoftDeleteAsync(course.Id, cancellationToken).ConfigureAwait(false);
        await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success("Course archived.", true);
    }

    public async Task<AppResponse<AcademicPage<CourseResponse>>> Handle(GetCoursesQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);

        IQueryable<Course> Filter(IQueryable<Course> query)
        {
            if (request.DepartmentId is { } departmentId)
            {
                query = query.Where(item => item.DepartmentId == departmentId);
            }

#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper and Contains to SQL.
            return search is null ? query : query.Where(item => item.Code.Contains(search) || item.Title.ToUpper().Contains(search));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await unit.Courses.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var items = await unit.Courses.ListAsync(query => Filter(query).OrderBy(item => item.Code).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<CourseResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    private async Task<AppResponse<CourseResponse>?> CheckAsync(Guid departmentId, string code, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (!await unit.Departments.AnyAsync(item => item.Id == departmentId, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<CourseResponse>("Choose an existing department.");
        }

        if (await unit.Courses.AnyAsync(item => item.Code == code && item.Id != exceptId, cancellationToken).ConfigureAwait(false))
        {
            return AcademicOutcome.Conflict<CourseResponse>("A course with this code already exists.");
        }

        return null;
    }
}
