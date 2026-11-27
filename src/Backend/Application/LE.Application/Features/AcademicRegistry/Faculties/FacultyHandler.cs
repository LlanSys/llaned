using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Faculties;

internal sealed class FacultyHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<CreateFacultyCommand, AppResponse<FacultyResponse>>,
        IRequestHandler<UpdateFacultyCommand, AppResponse<FacultyResponse>>,
        IRequestHandler<ArchiveFacultyCommand, AppResponse<bool>>,
        IRequestHandler<GetFacultiesQuery, AppResponse<AcademicPage<FacultyResponse>>>
{
    public Task<AppResponse<FacultyResponse>> Handle(CreateFacultyCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var faculty = Faculty.Create(request.Request.Code, request.Request.Name);

            if (await CodeTakenAsync(faculty.Code, null, cancellationToken).ConfigureAwait(false))
            {
                return AcademicOutcome.Conflict<FacultyResponse>("A faculty with this code already exists.");
            }

            await unit.Faculties.CreateAsync(faculty, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Faculty created.", faculty.ToResponse());
        });
    }

    public Task<AppResponse<FacultyResponse>> Handle(UpdateFacultyCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var faculty = await unit.Faculties.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (faculty is null)
            {
                return AppResponses.NotFound<FacultyResponse>("Faculty not found.");
            }

            var code = AcademicCode.Require(request.Request.Code, "Faculty code");

            if (await CodeTakenAsync(code, faculty.Id, cancellationToken).ConfigureAwait(false))
            {
                return AcademicOutcome.Conflict<FacultyResponse>("A faculty with this code already exists.");
            }

            faculty.Update(code, request.Request.Name);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Faculty updated.", faculty.ToResponse());
        });
    }

    public async Task<AppResponse<bool>> Handle(ArchiveFacultyCommand request, CancellationToken cancellationToken)
    {
        var faculty = await unit.Faculties.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

        if (faculty is null)
        {
            return AppResponses.NotFound<bool>("Faculty not found.");
        }

        if (await unit.Departments.AnyAsync(department => department.FacultyId == faculty.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("Archive this faculty's departments first.");
        }

        await unit.Faculties.SoftDeleteAsync(faculty.Id, cancellationToken).ConfigureAwait(false);
        await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success("Faculty archived.", true);
    }

    public async Task<AppResponse<AcademicPage<FacultyResponse>>> Handle(GetFacultiesQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);

        IQueryable<Faculty> Filter(IQueryable<Faculty> query)
        {
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper and Contains to SQL.
            return search is null ? query : query.Where(item => item.Code.Contains(search) || item.Name.ToUpper().Contains(search));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await unit.Faculties.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var items = await unit.Faculties.ListAsync(query => Filter(query).OrderBy(item => item.Code).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<FacultyResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    private Task<bool> CodeTakenAsync(string code, Guid? exceptId, CancellationToken cancellationToken)
    {
        return unit.Faculties.AnyAsync(item => item.Code == code && item.Id != exceptId, cancellationToken);
    }
}
