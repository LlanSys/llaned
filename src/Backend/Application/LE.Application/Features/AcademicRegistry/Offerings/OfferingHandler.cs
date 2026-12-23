using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>
/// Course offerings and lecturer assignment. Lecturers are IAM users referenced by their stable user
/// identifier only; this context never reads IAM entities or persistence, and checks a new assignment through IAM's
/// staff directory.
/// </summary>
internal sealed class OfferingHandler(IAcademicRegistryUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<CreateOfferingCommand, AppResponse<OfferingDetailResponse>>,
        IRequestHandler<AssignLecturerCommand, AppResponse<OfferingDetailResponse>>,
        IRequestHandler<UnassignLecturerCommand, AppResponse<OfferingDetailResponse>>,
        IRequestHandler<ChangeOfferingStatusCommand, AppResponse<OfferingDetailResponse>>,
        IRequestHandler<GetOfferingsQuery, AppResponse<AcademicPage<OfferingResponse>>>,
        IRequestHandler<GetOfferingQuery, AppResponse<OfferingDetailResponse>>
{
    public Task<AppResponse<OfferingDetailResponse>> Handle(CreateOfferingCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var offering = CourseOffering.Create(body.CourseId, body.TermId, body.GroupCode);

            if (!await unit.Courses.AnyAsync(item => item.Id == offering.CourseId, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<OfferingDetailResponse>("Choose an existing course.");
            }

            var term = await unit.Terms.FirstOrDefaultAsync(item => item.Id == offering.TermId, cancellationToken).ConfigureAwait(false);

            if (term is null)
            {
                return AppResponses.Failure<OfferingDetailResponse>("Choose an existing term.");
            }

            term.EnsureOpen();

            if (await unit.Offerings.AnyAsync(item => item.CourseId == offering.CourseId && item.TermId == offering.TermId
                && item.GroupCode == offering.GroupCode, cancellationToken).ConfigureAwait(false))
            {
                return AcademicOutcome.Conflict<OfferingDetailResponse>("This course is already offered to that group in the term.");
            }

            await unit.Offerings.CreateAsync(offering, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return await DetailAsync(offering.Id, "Offering created.", cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<AppResponse<OfferingDetailResponse>> Handle(AssignLecturerCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.OfferingId, async offering =>
        {
            var role = AcademicOutcome.ParseEnum<LecturerRole>(request.Request.Role, "Choose a supported lecturer role.");
            await EnsureTermOpenAsync(offering.TermId, cancellationToken).ConfigureAwait(false);
            await sender.EnsureActiveStaffAsync(request.Request.UserId, cancellationToken).ConfigureAwait(false);
            offering.AssignLecturer(request.Request.UserId, role, clock.GetUtcNow());
            return "Lecturer assigned.";
        }, cancellationToken);
    }

    public Task<AppResponse<OfferingDetailResponse>> Handle(UnassignLecturerCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.OfferingId, async offering =>
        {
            await EnsureTermOpenAsync(offering.TermId, cancellationToken).ConfigureAwait(false);
            offering.UnassignLecturer(request.UserId);
            return "Lecturer removed.";
        }, cancellationToken);
    }

    public Task<AppResponse<OfferingDetailResponse>> Handle(ChangeOfferingStatusCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.OfferingId, async offering =>
        {
            if (request.Activate)
            {
                await EnsureTermOpenAsync(offering.TermId, cancellationToken).ConfigureAwait(false);
                offering.Activate();
                return "Offering activated.";
            }

            offering.Close();
            return "Offering closed.";
        }, cancellationToken);
    }

    public async Task<AppResponse<AcademicPage<OfferingResponse>>> Handle(GetOfferingsQuery request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        var search = AcademicOutcome.SearchTerm(request.Search);
        List<Guid>? matchingCourses = null;

        if (search is not null)
        {
            matchingCourses = await unit.Courses.ListAsync(query => unit.Courses
                .WhereAnyContains(query, search, item => item.Code, item => item.Title)
                .Select(item => item.Id), cancellationToken).ConfigureAwait(false);
        }

        IQueryable<CourseOffering> Filter(IQueryable<CourseOffering> query)
        {
            if (request.TermId is { } termId)
            {
                query = query.Where(item => item.TermId == termId);
            }

            return matchingCourses is null ? query : query.Where(item => matchingCourses.Contains(item.CourseId));
        }

        var total = await unit.Offerings.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var rows = await unit.Offerings.ListAsync(query => Filter(query)
            .OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new OfferingRow(item.Id, item.CourseId, item.TermId, item.GroupCode, item.Status,
                item.Lecturers.Count())), cancellationToken).ConfigureAwait(false);

        var items = await MapAsync(rows, cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new AcademicPage<OfferingResponse>(items, total, page, pageSize));
    }

    public async Task<AppResponse<OfferingDetailResponse>> Handle(GetOfferingQuery request, CancellationToken cancellationToken)
    {
        return await DetailAsync(request.OfferingId, "Offering loaded.", cancellationToken).ConfigureAwait(false);
    }

    private Task<AppResponse<OfferingDetailResponse>> ChangeAsync(
        Guid offeringId,
        Func<CourseOffering, Task<string>> change,
        CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var offering = await unit.Offerings.FindWithLecturersAsync(offeringId, cancellationToken).ConfigureAwait(false);

            if (offering is null)
            {
                return AppResponses.NotFound<OfferingDetailResponse>("Offering not found.");
            }

            var message = await change(offering).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            return await DetailAsync(offering.Id, message, cancellationToken).ConfigureAwait(false);
        });
    }

    private async Task EnsureTermOpenAsync(Guid termId, CancellationToken cancellationToken)
    {
        var term = await unit.Terms.FirstOrDefaultAsync(item => item.Id == termId, cancellationToken).ConfigureAwait(false);
        term?.EnsureOpen();
    }

    private async Task<AppResponse<OfferingDetailResponse>> DetailAsync(Guid offeringId, string message, CancellationToken cancellationToken)
    {
        var offering = await unit.Offerings.FirstOrDefaultAsync(query => query.Where(item => item.Id == offeringId)
            .Select(item => new
            {
                Row = new OfferingRow(item.Id, item.CourseId, item.TermId, item.GroupCode, item.Status, item.Lecturers.Count()),
                Lecturers = item.Lecturers.OrderBy(lecturer => lecturer.Role).ThenBy(lecturer => lecturer.CreatedAt)
                    .Select(lecturer => new OfferingLecturerResponse(lecturer.UserId, lecturer.Role.ToString(), lecturer.CreatedAt))
                    .ToList()
            }), cancellationToken).ConfigureAwait(false);

        if (offering is null)
        {
            return AppResponses.NotFound<OfferingDetailResponse>("Offering not found.");
        }

        var mapped = await MapAsync([offering.Row], cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(message, new OfferingDetailResponse(mapped[0], offering.Lecturers));
    }

    private async Task<List<OfferingResponse>> MapAsync(IReadOnlyList<OfferingRow> rows, CancellationToken cancellationToken)
    {
        var courseIds = rows.Select(row => row.CourseId).Distinct().ToList();
        var termIds = rows.Select(row => row.TermId).Distinct().ToList();
        var courses = (await unit.Courses.ListAsync(query => query.Where(item => courseIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Code, item.Title }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var terms = (await unit.Terms.ListAsync(query => query.Where(item => termIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Name }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        return rows.Select(row => new OfferingResponse(
            row.Id,
            row.CourseId,
            courses.TryGetValue(row.CourseId, out var course) ? course.Code : string.Empty,
            course?.Title ?? string.Empty,
            row.TermId,
            terms.TryGetValue(row.TermId, out var term) ? term.Name : string.Empty,
            row.GroupCode,
            row.Status.ToString(),
            row.LecturerCount)).ToList();
    }

    private sealed record OfferingRow(Guid Id, Guid CourseId, Guid TermId, string GroupCode, OfferingStatus Status, int LecturerCount);
}
