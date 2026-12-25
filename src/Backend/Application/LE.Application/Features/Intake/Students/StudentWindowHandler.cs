using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Assessment.Booklets;
using LE.Application.Features.Intake.Common;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>
/// Student reads: their windows, one window with its receipt, and their own booklet. The student comes from the
/// account, enrollment from the named AcademicRegistry query and the booklet from the named Assessment query.
/// </summary>
internal sealed class StudentWindowHandler(IIntakeUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<GetStudentWindowsQuery, AppResponse<AcademicPage<StudentWindowResponse>>>,
        IRequestHandler<GetStudentWindowQuery, AppResponse<StudentWindowDetailResponse>>,
        IRequestHandler<GetStudentReceiptQuery, AppResponse<StudentReceiptResponse>>,
        IRequestHandler<GetWindowBookletQuery, AppResponse<BookletFile>>
{
    private static readonly TimeSpan RecentlyClosed = TimeSpan.FromDays(60);

    public async Task<AppResponse<AcademicPage<StudentWindowResponse>>> Handle(GetStudentWindowsQuery request, CancellationToken cancellationToken)
    {
        var enrollments = await StudentWindowViews.EnrollmentsAsync(sender, request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var offeringIds = enrollments?.ActiveOfferingIds ?? [];
        var now = clock.GetUtcNow();
        var since = now - RecentlyClosed;
        var rows = offeringIds.Count == 0 ? [] : await unit.Batches.ListAsync(query => query
            .Where(batch => batch.Source == IntakeBatchSource.StudentSubmission && offeringIds.Contains(batch.CourseOfferingId)
                && (batch.Status == IntakeBatchStatus.Open || batch.DueAt >= since))
            .OrderBy(batch => batch.DueAt).ThenBy(batch => batch.Id)
            .Select(batch => new { batch.Id, batch.Status, batch.DueAt, batch.GraceMinutes }), cancellationToken).ConfigureAwait(false);

        // A window closes at its deadline plus its own grace period, so closed windows go last before the page is cut.
        // The sort is stable and keeps the deadline order. Only the page's windows load in full.
        var ordered = rows.OrderBy(row => row.Status != IntakeBatchStatus.Open || now >= row.DueAt?.AddMinutes(row.GraceMinutes) ? 1 : 0)
            .Select(row => row.Id).ToList();

        var position = ListPaging.Resolve(request.Page, request.PageSize, ordered.Count);
        var ids = ordered.Skip(position.Skip).Take(position.PageSize).ToList();
        IReadOnlyList<StudentWindowResponse> items = ids.Count == 0 ? []
            : await WindowsAsync(ids, request.Actor.StudentId, now, cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<StudentWindowResponse>(items, ordered.Count, position.Page, position.PageSize));
    }

    public async Task<AppResponse<StudentWindowDetailResponse>> Handle(GetStudentWindowQuery request, CancellationToken cancellationToken)
    {
        var enrollments = await StudentWindowViews.EnrollmentsAsync(sender, request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var batch = await StudentWindowViews.LoadWindowAsync(unit, enrollments, request.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return StudentWindowViews.NotFound<StudentWindowDetailResponse>();
        }

        var uploads = await StudentWindowViews.UploadsAsync(unit, [batch.Id], request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var offerings = await OfferingsAsync([batch.CourseOfferingId], cancellationToken).ConfigureAwait(false);
        var titles = await IntakeViews.ExamTitlesAsync(sender, [batch.ExamId], cancellationToken).ConfigureAwait(false);
        var current = StudentWindowViews.Current(uploads);
        var window = StudentWindowViews.ToWindow(batch, offerings.GetValueOrDefault(batch.CourseOfferingId), titles.GetValueOrDefault(batch.ExamId), uploads,
            clock.GetUtcNow());

        return AppResponses.Success(new StudentWindowDetailResponse(window, current is null ? null : StudentWindowViews.ToReceipt(current),
            uploads.Select(StudentWindowViews.ToReceipt).ToList()));
    }

    public async Task<AppResponse<StudentReceiptResponse>> Handle(GetStudentReceiptQuery request, CancellationToken cancellationToken)
    {
        var enrollments = await StudentWindowViews.EnrollmentsAsync(sender, request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var batch = await StudentWindowViews.LoadWindowAsync(unit, enrollments, request.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return StudentWindowViews.NotFound<StudentReceiptResponse>();
        }

        var uploads = await StudentWindowViews.UploadsAsync(unit, [batch.Id], request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var current = StudentWindowViews.Current(uploads);
        return current is null
            ? AppResponses.NotFound<StudentReceiptResponse>("You have not uploaded a script for this exam yet.")
            : AppResponses.Success(StudentWindowViews.ToReceipt(current));
    }

    public async Task<AppResponse<BookletFile>> Handle(GetWindowBookletQuery request, CancellationToken cancellationToken)
    {
        var enrollments = await StudentWindowViews.EnrollmentsAsync(sender, request.Actor.StudentId, cancellationToken).ConfigureAwait(false);
        var batch = await StudentWindowViews.LoadWindowAsync(unit, enrollments, request.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return StudentWindowViews.NotFound<BookletFile>();
        }

        if (!batch.AcceptsStudentUploadAt(clock.GetUtcNow()))
        {
            return AppResponses.Failure<BookletFile>("The booklet can be downloaded only while the submission window is open.");
        }

        return await sender.Send(new GetBookletForStudentQuery(batch.ExamId, request.Actor.StudentId), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The windows with these ids, in the order given.</summary>
    private async Task<IReadOnlyList<StudentWindowResponse>> WindowsAsync(
        IReadOnlyCollection<Guid> ids,
        Guid studentId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var batches = (await unit.Batches.ListAsync(query => query.Where(batch => ids.Contains(batch.Id)), cancellationToken).ConfigureAwait(false))
            .ToDictionary(batch => batch.Id);

        var uploads = (await StudentWindowViews.UploadsAsync(unit, ids, studentId, cancellationToken).ConfigureAwait(false))
            .ToLookup(row => row.BatchId);

        var offerings = await OfferingsAsync(batches.Values.Select(batch => batch.CourseOfferingId).Distinct().ToList(), cancellationToken).ConfigureAwait(false);
        var titles = await IntakeViews.ExamTitlesAsync(sender, batches.Values.Select(batch => batch.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        return ids.Where(batches.ContainsKey).Select(id => batches[id])
            .Select(batch => StudentWindowViews.ToWindow(batch, offerings.GetValueOrDefault(batch.CourseOfferingId), titles.GetValueOrDefault(batch.ExamId),
                uploads[batch.Id].ToList(), now))
            .ToList();
    }

    private async Task<IReadOnlyDictionary<Guid, OfferingAccessResponse>> OfferingsAsync(
        IReadOnlyCollection<Guid> offeringIds,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingAccessQuery(offeringIds, string.Empty), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.OfferingId);
    }
}
