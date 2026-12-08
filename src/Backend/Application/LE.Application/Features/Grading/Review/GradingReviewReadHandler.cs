using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Grading.Review;

/// <summary>Serves the named reads of grades that Review uses.</summary>
internal sealed class GradingReviewReadHandler(IGradingUnitOfWork unit)
    : IRequestHandler<GetGradesForReviewQuery, AppResponse<GradesForReview>>,
        IRequestHandler<GetGradeForReviewQuery, AppResponse<GradeForReview>>,
        IRequestHandler<GetGradedBatchesForReviewQuery, AppResponse<IReadOnlyList<GradedBatchForReview>>>
{
    public async Task<AppResponse<GradesForReview>> Handle(GetGradesForReviewQuery request, CancellationToken cancellationToken)
    {
        var scriptIds = request.ScriptIds?.Distinct().ToList();
        var hasFinishedRun = await unit.Runs.AnyAsync(run => run.BatchId == request.BatchId && (run.Status == GradingRunStatus.Completed
            || run.Status == GradingRunStatus.CompletedWithReview || run.Status == GradingRunStatus.Failed), cancellationToken).ConfigureAwait(false);

        var grades = await ReadAsync(query =>
        {
            var current = query.Where(grade => grade.BatchId == request.BatchId && grade.IsCurrent);
            return scriptIds is null ? current : current.Where(grade => scriptIds.Contains(grade.ScriptId));
        }, cancellationToken).ConfigureAwait(false);

        // A grade that a cancelled run left pending never finishes, so only open runs count as waiting.
        var openRuns = await unit.Runs.ListAsync(query => query.Where(run => run.BatchId == request.BatchId && run.Status != GradingRunStatus.Cancelled)
            .Select(run => run.Id), cancellationToken).ConfigureAwait(false);

        var pending = await unit.ScriptGrades.ListAsync(query => query.Where(grade => openRuns.Contains(grade.RunId)
            && grade.Status == ScriptGradeStatus.Pending).Select(grade => grade.ScriptId), cancellationToken).ConfigureAwait(false);

        // A script can hold a current grade for more than one scheme version; the newest grade is the one to review.
        var newest = grades.GroupBy(row => row.ScriptId)
            .Select(group => ToGrade(group.OrderByDescending(row => row.GradedAt).ThenByDescending(row => row.Id).First()))
            .ToList();

        return AppResponses.Success(new GradesForReview(hasFinishedRun, newest, pending.ToHashSet()));
    }

    public async Task<AppResponse<GradeForReview>> Handle(GetGradeForReviewQuery request, CancellationToken cancellationToken)
    {
        var grades = await ReadAsync(query => query.Where(grade => grade.Id == request.GradeId), cancellationToken).ConfigureAwait(false);
        return grades.Count == 0 ? AppResponses.NotFound<GradeForReview>("Script grade not found.") : AppResponses.Success(ToGrade(grades[0]));
    }

    public async Task<AppResponse<IReadOnlyList<GradedBatchForReview>>> Handle(GetGradedBatchesForReviewQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<GradedBatchForReview> batches = await unit.Runs.ListAsync(query => query
            .Where(run => run.Status == GradingRunStatus.Completed || run.Status == GradingRunStatus.CompletedWithReview
                || run.Status == GradingRunStatus.Failed)
            .Select(run => new { run.BatchId, run.CourseOfferingId })
            .Distinct()
            .Select(run => new GradedBatchForReview(run.BatchId, run.CourseOfferingId)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(batches);
    }

    private Task<List<GradeRow>> ReadAsync(Func<IQueryable<ScriptGrade>, IQueryable<ScriptGrade>> filter, CancellationToken cancellationToken)
    {
        return unit.ScriptGrades.ListAsync(query => filter(query).Select(grade => new GradeRow(grade.Id, grade.ScriptId, grade.SchemeVersion,
            grade.MaxMarks, grade.Status, grade.StatusDetail, grade.GradedAt,
            grade.Answers.Select(answer => new AnswerForReview(answer.QuestionId, answer.PartId, answer.Reading, answer.ChosenOptions, answer.Score,
                answer.Confidence, answer.PageRefs, answer.NeedsReview, answer.ReviewReason,
                answer.Criteria.OrderBy(item => item.CriterionOrder).Select(item => new CriterionForReview(item.CriterionOrder, item.Description,
                    item.Score, item.MaxMarks, item.Reason)).ToList())).ToList())), cancellationToken);
    }

    private static GradeForReview ToGrade(GradeRow row)
    {
        // A whole-script reason on a grade that needs review means nothing on it was scored.
        var usable = row.Status == ScriptGradeStatus.Graded || (row.Status == ScriptGradeStatus.NeedsReview && row.StatusDetail is null);
        return new GradeForReview(row.Id, row.ScriptId, row.SchemeVersion, row.MaxMarks, row.Status == ScriptGradeStatus.Graded, usable, row.Answers);
    }

    private sealed record GradeRow(
        Guid Id,
        Guid ScriptId,
        int SchemeVersion,
        decimal MaxMarks,
        ScriptGradeStatus Status,
        string? StatusDetail,
        DateTimeOffset? GradedAt,
        IReadOnlyList<AnswerForReview> Answers);
}
