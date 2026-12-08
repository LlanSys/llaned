using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Marks;

/// <summary>
/// Student reads of released marks. Only the total, each question's mark and the comment to the student leave here;
/// suggestions, AI reasons, internal reasons and moderation stay with staff.
/// </summary>
internal sealed class StudentMarkHandler(IReviewUnitOfWork unit, ISender sender)
    : IRequestHandler<GetStudentMarksQuery, AppResponse<IReadOnlyList<StudentMarkResponse>>>,
        IRequestHandler<GetStudentMarkQuery, AppResponse<StudentMarkDetailResponse>>
{
    public async Task<AppResponse<IReadOnlyList<StudentMarkResponse>>> Handle(GetStudentMarksQuery request, CancellationToken cancellationToken)
    {
        return AppResponses.Success(await ReleasedAsync(request.StudentId, null, cancellationToken).ConfigureAwait(false));
    }

    public async Task<AppResponse<StudentMarkDetailResponse>> Handle(GetStudentMarkQuery request, CancellationToken cancellationToken)
    {
        var summaries = await ReleasedAsync(request.StudentId, request.Id, cancellationToken).ConfigureAwait(false);

        if (summaries.Count == 0)
        {
            return AppResponses.NotFound<StudentMarkDetailResponse>("Marks not found.");
        }

        var answers = await unit.Scripts.ListAsync(query => query.Where(script => script.Id == request.Id && script.StudentId == request.StudentId)
            .SelectMany(script => script.Answers)
            .OrderBy(answer => answer.AnswerOrder)
            .Select(answer => new StudentAnswerMarkResponse(answer.Label, answer.FinalMark ?? 0m, answer.MaxMarks, answer.StudentComment)),
            cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new StudentMarkDetailResponse(summaries[0], answers));
    }

    private async Task<IReadOnlyList<StudentMarkResponse>> ReleasedAsync(Guid studentId, Guid? id, CancellationToken cancellationToken)
    {
        var scripts = await unit.Scripts.ListAsync(query =>
        {
            var own = query.Where(script => script.StudentId == studentId && !script.IsExcluded && script.Status == ScriptReviewStatus.Approved);
            return (id is { } wanted ? own.Where(script => script.Id == wanted) : own)
                .Select(script => new { script.Id, script.BatchReviewId, script.TotalMarks, script.MaxMarks });
        }, cancellationToken).ConfigureAwait(false);

        var reviewIds = scripts.Select(script => script.BatchReviewId).Distinct().ToList();
        var reviews = (await unit.Batches.ListAsync(query => query.Where(review => reviewIds.Contains(review.Id)
            && review.Status == BatchReviewStatus.Released && review.ReleasedAt != null), cancellationToken).ConfigureAwait(false))
            .ToDictionary(review => review.Id);

        var titles = await ReviewViews.ExamTitlesAsync(sender, reviews.Values.Select(review => review.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var offerings = await ReviewViews.OfferingsAsync(sender, reviews.Values.Select(review => review.CourseOfferingId).Distinct().ToList(),
            string.Empty, cancellationToken).ConfigureAwait(false);

        return scripts.Where(script => reviews.ContainsKey(script.BatchReviewId)).Select(script =>
        {
            var review = reviews[script.BatchReviewId];
            var offering = offerings.GetValueOrDefault(review.CourseOfferingId);
            return new StudentMarkResponse(script.Id, titles.GetValueOrDefault(review.ExamId) ?? "Exam", offering?.CourseCode ?? string.Empty,
                offering?.CourseTitle ?? string.Empty, offering?.TermName ?? string.Empty, script.TotalMarks, script.MaxMarks, review.ReleasedAt!.Value);
        }).OrderByDescending(mark => mark.ReleasedAt).ToList();
    }
}
