using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Departments.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Departments;

internal sealed class DepartmentHandler(IAcademicRegistryUnitOfWork unit, ISender sender)
    : IRequestHandler<CreateDepartmentCommand, AppResponse<DepartmentResponse>>,
        IRequestHandler<UpdateDepartmentCommand, AppResponse<DepartmentResponse>>,
        IRequestHandler<ArchiveDepartmentCommand, AppResponse<bool>>,
        IRequestHandler<GetDepartmentsQuery, AppResponse<AcademicPage<DepartmentResponse>>>
{
    public Task<AppResponse<DepartmentResponse>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var department = Department.Create(body.FacultyId, body.Code, body.Name, body.HeadOfDepartmentUserId);
            var problem = await CheckAsync(department.FacultyId, department.Code, null, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            await EnsureHeadAsync(department.HeadOfDepartmentUserId, null, cancellationToken).ConfigureAwait(false);
            await unit.Departments.CreateAsync(department, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Department created.", department.ToResponse());
        });
    }

    public Task<AppResponse<DepartmentResponse>> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var department = await unit.Departments.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (department is null)
            {
                return AppResponses.NotFound<DepartmentResponse>("Department not found.");
            }

            var body = request.Request;
            var code = AcademicCode.Require(body.Code, "Department code");
            var problem = await CheckAsync(body.FacultyId, code, department.Id, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            await EnsureHeadAsync(AcademicReference.OptionalUserId(body.HeadOfDepartmentUserId), department.HeadOfDepartmentUserId,
                cancellationToken).ConfigureAwait(false);

            department.Update(body.FacultyId, code, body.Name, body.HeadOfDepartmentUserId);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Department updated.", department.ToResponse());
        });
    }

    public async Task<AppResponse<bool>> Handle(ArchiveDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await unit.Departments.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

        if (department is null)
        {
            return AppResponses.NotFound<bool>("Department not found.");
        }

        if (await unit.Programmes.AnyAsync(item => item.DepartmentId == department.Id, cancellationToken).ConfigureAwait(false)
            || await unit.Courses.AnyAsync(item => item.DepartmentId == department.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("Archive this department's programmes and courses first.");
        }

        await unit.Departments.SoftDeleteAsync(department.Id, cancellationToken).ConfigureAwait(false);
        await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success("Department archived.", true);
    }

    public async Task<AppResponse<AcademicPage<DepartmentResponse>>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);

        IQueryable<Department> Filter(IQueryable<Department> query)
        {
            if (request.FacultyId is { } facultyId)
            {
                query = query.Where(item => item.FacultyId == facultyId);
            }

            return search is null ? query : unit.Departments.WhereAnyContains(query, search, item => item.Code, item => item.Name);
        }

        var total = await unit.Departments.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var items = await unit.Departments.ListAsync(query => Filter(query).OrderBy(item => item.Code).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<DepartmentResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    /// <summary>Checks a newly chosen head only, so a department whose head has since left can still be edited.</summary>
    private async Task EnsureHeadAsync(string? userId, string? currentUserId, CancellationToken cancellationToken)
    {
        if (userId is not null && !string.Equals(userId, currentUserId, StringComparison.Ordinal))
        {
            await sender.EnsureActiveStaffAsync(userId, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<AppResponse<DepartmentResponse>?> CheckAsync(Guid facultyId, string code, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (!await unit.Faculties.AnyAsync(item => item.Id == facultyId, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<DepartmentResponse>("Choose an existing faculty.");
        }

        if (await unit.Departments.AnyAsync(item => item.Code == code && item.Id != exceptId, cancellationToken).ConfigureAwait(false))
        {
            return AcademicOutcome.Conflict<DepartmentResponse>("A department with this code already exists.");
        }

        return null;
    }
}
