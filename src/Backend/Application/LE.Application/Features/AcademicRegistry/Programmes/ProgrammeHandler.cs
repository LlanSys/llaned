using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Programmes.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Programmes;

internal sealed class ProgrammeHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<CreateProgrammeCommand, AppResponse<ProgrammeResponse>>,
        IRequestHandler<UpdateProgrammeCommand, AppResponse<ProgrammeResponse>>,
        IRequestHandler<ArchiveProgrammeCommand, AppResponse<bool>>,
        IRequestHandler<GetProgrammesQuery, AppResponse<AcademicPage<ProgrammeResponse>>>
{
    public Task<AppResponse<ProgrammeResponse>> Handle(CreateProgrammeCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var level = AcademicOutcome.ParseEnum<ProgrammeLevel>(body.Level, "Choose a supported programme level.");
            var programme = Programme.Create(body.DepartmentId, body.Code, body.Name, level, body.DurationTerms);
            var problem = await CheckAsync(programme.DepartmentId, programme.Code, null, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            await unit.Programmes.CreateAsync(programme, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Programme created.", programme.ToResponse());
        });
    }

    public Task<AppResponse<ProgrammeResponse>> Handle(UpdateProgrammeCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var programme = await unit.Programmes.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (programme is null)
            {
                return AppResponses.NotFound<ProgrammeResponse>("Programme not found.");
            }

            var body = request.Request;
            var level = AcademicOutcome.ParseEnum<ProgrammeLevel>(body.Level, "Choose a supported programme level.");
            var code = AcademicCode.Require(body.Code, "Programme code");
            var problem = await CheckAsync(body.DepartmentId, code, programme.Id, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            programme.Update(body.DepartmentId, code, body.Name, level, body.DurationTerms);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Programme updated.", programme.ToResponse());
        });
    }

    public async Task<AppResponse<bool>> Handle(ArchiveProgrammeCommand request, CancellationToken cancellationToken)
    {
        var programme = await unit.Programmes.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

        if (programme is null)
        {
            return AppResponses.NotFound<bool>("Programme not found.");
        }

        await unit.Programmes.SoftDeleteAsync(programme.Id, cancellationToken).ConfigureAwait(false);
        await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success("Programme archived.", true);
    }

    public async Task<AppResponse<AcademicPage<ProgrammeResponse>>> Handle(GetProgrammesQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);

        IQueryable<Programme> Filter(IQueryable<Programme> query)
        {
            if (request.DepartmentId is { } departmentId)
            {
                query = query.Where(item => item.DepartmentId == departmentId);
            }

#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper and Contains to SQL.
            return search is null ? query : query.Where(item => item.Code.Contains(search) || item.Name.ToUpper().Contains(search));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await unit.Programmes.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var items = await unit.Programmes.ListAsync(query => Filter(query).OrderBy(item => item.Code).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<ProgrammeResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    private async Task<AppResponse<ProgrammeResponse>?> CheckAsync(Guid departmentId, string code, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (!await unit.Departments.AnyAsync(item => item.Id == departmentId, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<ProgrammeResponse>("Choose an existing department.");
        }

        if (await unit.Programmes.AnyAsync(item => item.Code == code && item.Id != exceptId, cancellationToken).ConfigureAwait(false))
        {
            return AcademicOutcome.Conflict<ProgrammeResponse>("A programme with this code already exists.");
        }

        return null;
    }
}
