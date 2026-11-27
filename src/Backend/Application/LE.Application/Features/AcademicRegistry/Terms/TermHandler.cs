using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Terms;

internal sealed class TermHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<CreateTermCommand, AppResponse<TermResponse>>,
        IRequestHandler<UpdateTermCommand, AppResponse<TermResponse>>,
        IRequestHandler<ActivateTermCommand, AppResponse<TermResponse>>,
        IRequestHandler<CloseTermCommand, AppResponse<TermResponse>>,
        IRequestHandler<GetTermsQuery, AppResponse<AcademicPage<TermResponse>>>
{
    public Task<AppResponse<TermResponse>> Handle(CreateTermCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var kind = AcademicOutcome.ParseEnum<TermKind>(body.Kind, "Choose a supported term kind.");
            var term = AcademicTerm.Create(body.Name, kind, body.StartsOn, body.EndsOn);

            if (await NameTakenAsync(term.Name, null, cancellationToken).ConfigureAwait(false))
            {
                return AcademicOutcome.Conflict<TermResponse>("A term with this name already exists.");
            }

            await unit.Terms.CreateAsync(term, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Term created.", term.ToResponse());
        });
    }

    public Task<AppResponse<TermResponse>> Handle(UpdateTermCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var term = await unit.Terms.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (term is null)
            {
                return AppResponses.NotFound<TermResponse>("Term not found.");
            }

            var body = request.Request;
            var kind = AcademicOutcome.ParseEnum<TermKind>(body.Kind, "Choose a supported term kind.");
            var name = body.Name.Trim();

            if (await NameTakenAsync(name, term.Id, cancellationToken).ConfigureAwait(false))
            {
                return AcademicOutcome.Conflict<TermResponse>("A term with this name already exists.");
            }

            if (term.Status == TermStatus.Active
                && await OverlapsActiveAsync(term.Id, body.StartsOn, body.EndsOn, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<TermResponse>("Another active term overlaps these dates.");
            }

            term.Update(name, kind, body.StartsOn, body.EndsOn);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Term updated.", term.ToResponse());
        });
    }

    public Task<AppResponse<TermResponse>> Handle(ActivateTermCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var term = await unit.Terms.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (term is null)
            {
                return AppResponses.NotFound<TermResponse>("Term not found.");
            }

            var overlaps = await OverlapsActiveAsync(term.Id, term.StartsOn, term.EndsOn, cancellationToken).ConfigureAwait(false);
            term.Activate(overlaps);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Term activated.", term.ToResponse());
        });
    }

    public Task<AppResponse<TermResponse>> Handle(CloseTermCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var term = await unit.Terms.FindByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (term is null)
            {
                return AppResponses.NotFound<TermResponse>("Term not found.");
            }

            term.Close();
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Term closed.", term.ToResponse());
        });
    }

    public async Task<AppResponse<AcademicPage<TermResponse>>> Handle(GetTermsQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);
        TermStatus? status = Enum.TryParse<TermStatus>(request.Status, true, out var parsed) ? parsed : null;

        IQueryable<AcademicTerm> Filter(IQueryable<AcademicTerm> query)
        {
            if (status is { } wanted)
            {
                query = query.Where(item => item.Status == wanted);
            }

#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper and Contains to SQL.
            return search is null ? query : query.Where(item => item.Name.ToUpper().Contains(search));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await unit.Terms.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var items = await unit.Terms.ListAsync(query => Filter(query).OrderByDescending(item => item.StartsOn).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<TermResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    private Task<bool> NameTakenAsync(string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        return unit.Terms.AnyAsync(item => item.Name == name && item.Id != exceptId, cancellationToken);
    }

    private Task<bool> OverlapsActiveAsync(Guid termId, DateOnly startsOn, DateOnly endsOn, CancellationToken cancellationToken)
    {
        return unit.Terms.AnyAsync(item => item.Id != termId && item.Status == TermStatus.Active
            && item.StartsOn <= endsOn && startsOn <= item.EndsOn, cancellationToken);
    }
}
