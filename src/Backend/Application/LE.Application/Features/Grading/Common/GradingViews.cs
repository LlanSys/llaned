using System.Globalization;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Assessment.Intake;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Common;

/// <summary>Loads runs and grades with their row-level check and builds the read models shared by grading handlers.</summary>
internal static class GradingViews
{
    public const string RunNotFound = "Grading run not found.";
    public const string GradeNotFound = "Script grade not found.";
    public const string Hidden = "You are this exam's second marker, so its suggested marks stay hidden until moderation.";

    public static async Task<(GradingRun? Run, OfferingAccessResponse? Offering, AppError? Problem)> LoadRunAsync(
        IGradingUnitOfWork unit,
        ISender sender,
        IGradeBlinding blinding,
        GradingActor actor,
        Guid runId,
        CancellationToken cancellationToken)
    {
        var run = await unit.Runs.LoadAsync(runId, cancellationToken).ConfigureAwait(false);

        if (run is null)
        {
            return (null, null, AppError.NotFound(RunNotFound));
        }

        var offering = await OfferingAsync(sender, run.CourseOfferingId, actor.UserId, cancellationToken).ConfigureAwait(false);

        // Runs on offerings the actor cannot grade are hidden, matching Assessment's 404 rule.
        if (!GradingAccessRules.Allows(actor, offering))
        {
            return (null, null, AppError.NotFound(RunNotFound));
        }

        return await IsHiddenAsync(blinding, actor, run.BatchId, run.ExamId, cancellationToken).ConfigureAwait(false)
            ? (null, null, AppError.Forbidden(Hidden))
            : (run, offering, null);
    }

    public static async Task<(ScriptGrade? Grade, OfferingAccessResponse? Offering, AppError? Problem)> LoadGradeAsync(
        IGradingUnitOfWork unit,
        ISender sender,
        IGradeBlinding blinding,
        GradingActor actor,
        Guid scriptGradeId,
        CancellationToken cancellationToken)
    {
        var grade = await unit.ScriptGrades.LoadAsync(scriptGradeId, cancellationToken).ConfigureAwait(false);

        if (grade is null)
        {
            return (null, null, AppError.NotFound(GradeNotFound));
        }

        var offering = await OfferingAsync(sender, grade.CourseOfferingId, actor.UserId, cancellationToken).ConfigureAwait(false);

        if (!GradingAccessRules.Allows(actor, offering))
        {
            return (null, null, AppError.NotFound(GradeNotFound));
        }

        return await IsHiddenAsync(blinding, actor, grade.BatchId, grade.ExamId, cancellationToken).ConfigureAwait(false)
            ? (null, null, AppError.Forbidden(Hidden))
            : (grade, offering, null);
    }

    /// <summary>Whether the actor is about to mark this batch independently, so its suggestions must stay hidden.</summary>
    public static async Task<bool> IsHiddenAsync(IGradeBlinding blinding, GradingActor actor, Guid batchId, Guid examId, CancellationToken cancellationToken)
    {
        var hidden = await blinding.HiddenBatchesAsync(actor.UserId, [new GradedBatchKey(batchId, examId)], cancellationToken).ConfigureAwait(false);
        return hidden.Contains(batchId);
    }

    /// <summary>Every offering the actor may grade.</summary>
    public static async Task<IReadOnlyDictionary<Guid, OfferingAccessResponse>> AllowedOfferingsAsync(
        ISender sender,
        GradingActor actor,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStaffOfferingsQuery(actor.UserId, actor.ManageAll), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).Where(offering => GradingAccessRules.Allows(actor, offering)).ToDictionary(item => item.OfferingId);
    }

    public static async Task<IReadOnlyDictionary<Guid, OfferingAccessResponse>> OfferingsAsync(
        ISender sender,
        IReadOnlyCollection<Guid> offeringIds,
        string userId,
        CancellationToken cancellationToken)
    {
        if (offeringIds.Count == 0)
        {
            return new Dictionary<Guid, OfferingAccessResponse>();
        }

        var response = await sender.Send(new GetOfferingAccessQuery(offeringIds, userId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.OfferingId);
    }

    public static async Task<OfferingAccessResponse?> OfferingAsync(ISender sender, Guid offeringId, string userId, CancellationToken cancellationToken)
    {
        var map = await OfferingsAsync(sender, [offeringId], userId, cancellationToken).ConfigureAwait(false);
        return map.GetValueOrDefault(offeringId);
    }

    public static async Task<IReadOnlyDictionary<Guid, string>> ExamTitlesAsync(ISender sender, IReadOnlyCollection<Guid> examIds, CancellationToken cancellationToken)
    {
        if (examIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var response = await sender.Send(new GetPublishedExamsForIntakeQuery(null, examIds), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.ExamId, item => item.Title);
    }

    public static async Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(ISender sender, Guid offeringId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingRosterQuery(offeringId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).GroupBy(item => item.StudentId).ToDictionary(group => group.Key, group => group.First().FullName);
    }

    public static Task<List<ScriptGradeRow>> RowsAsync(
        IGradingUnitOfWork unit,
        Func<IQueryable<ScriptGrade>, IQueryable<ScriptGrade>> filter,
        CancellationToken cancellationToken)
    {
        return unit.ScriptGrades.ListAsync(query => filter(query)
            .Select(grade => new ScriptGradeRow(grade.Id, grade.RunId, grade.ScriptId, grade.StudentId, grade.RegistrationNumber, grade.Status,
                grade.StatusDetail, grade.TotalMarks, grade.MaxMarks, grade.ReviewCount, grade.IsCurrent, grade.SchemeVersion, grade.PageCount,
                grade.InputTokens, grade.OutputTokens, grade.EstimatedCostUsd, grade.CreatedAt, grade.GradedAt)), cancellationToken);
    }

    /// <summary>Each script's latest grade among the rows.</summary>
    public static List<ScriptGradeRow> Latest(IEnumerable<ScriptGradeRow> rows)
    {
        return rows.GroupBy(row => row.ScriptId)
            .Select(group => group.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).First())
            .OrderBy(row => row.RegistrationNumber, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.ScriptId)
            .ToList();
    }

    public static GradingRunSummaryResponse ToSummary(GradingRun run, OfferingAccessResponse? offering, string? examTitle)
    {
        ArgumentNullException.ThrowIfNull(run);
        return new GradingRunSummaryResponse(run.Id, run.BatchId, run.ExamId, examTitle ?? "Exam", run.CourseOfferingId,
            offering?.CourseCode ?? string.Empty, offering?.CourseTitle ?? string.Empty, offering?.TermName ?? string.Empty,
            offering?.GroupCode ?? string.Empty, run.SchemeVersion, run.Trigger.ToString(), run.Provider, run.Model, run.Status.ToString(),
            run.StatusDetail, run.TotalScripts, run.GradedScripts, run.ReviewScripts, run.FailedScripts, run.EstimatedCostUsd, run.QueuedAt,
            run.CompletedAt);
    }

    public static ScriptGradeSummaryResponse ToSummary(ScriptGradeRow row, IReadOnlyDictionary<Guid, string> names, IReadOnlySet<Guid>? lateScripts = null)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new ScriptGradeSummaryResponse(row.Id, row.RunId, row.ScriptId, row.StudentId, row.RegistrationNumber, names.GetValueOrDefault(row.StudentId),
            row.Status.ToString(), row.StatusDetail, row.TotalMarks, row.MaxMarks, row.ReviewCount, row.IsCurrent, row.SchemeVersion, row.PageCount,
            row.GradedAt, lateScripts?.Contains(row.ScriptId) == true);
    }

    /// <summary>Scripts in the batch that students uploaded late (named Intake read).</summary>
    public static async Task<IReadOnlySet<Guid>> LateScriptsAsync(ISender sender, Guid batchId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetLateScriptsForGradingQuery(batchId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToHashSet();
    }

    public static ScriptGradeRow ToRow(ScriptGrade grade)
    {
        ArgumentNullException.ThrowIfNull(grade);
        return new ScriptGradeRow(grade.Id, grade.RunId, grade.ScriptId, grade.StudentId, grade.RegistrationNumber, grade.Status, grade.StatusDetail,
            grade.TotalMarks, grade.MaxMarks, grade.ReviewCount, grade.IsCurrent, grade.SchemeVersion, grade.PageCount, grade.InputTokens,
            grade.OutputTokens, grade.EstimatedCostUsd, grade.CreatedAt, grade.GradedAt);
    }

    public static async Task<GradingRunDetailResponse> RunDetailAsync(
        IGradingUnitOfWork unit,
        ISender sender,
        GradingRun run,
        OfferingAccessResponse? offering,
        GradingActor actor,
        decimal? maxRunCostUsd,
        CancellationToken cancellationToken)
    {
        var rows = await RowsAsync(unit, query => query.Where(grade => grade.RunId == run.Id), cancellationToken).ConfigureAwait(false);
        var latest = Latest(rows);
        var names = await StudentNamesAsync(sender, run.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var titles = await ExamTitlesAsync(sender, [run.ExamId], cancellationToken).ConfigureAwait(false);
        var late = await LateScriptsAsync(sender, run.BatchId, cancellationToken).ConfigureAwait(false);
        var graded = latest.Where(row => row.Status is ScriptGradeStatus.Graded or ScriptGradeStatus.NeedsReview && row.MaxMarks > 0).ToList();
        decimal? average = graded.Count == 0 ? null : Math.Round(graded.Average(row => row.TotalMarks * 100m / row.MaxMarks), 1);
        var usage = new GradingUsageResponse(rows.Sum(row => row.InputTokens), rows.Sum(row => row.OutputTokens), rows.Sum(row => row.EstimatedCostUsd),
            average, maxRunCostUsd);

        return new GradingRunDetailResponse(ToSummary(run, offering, titles.GetValueOrDefault(run.ExamId)),
            latest.Select(row => ToSummary(row, names, late)).ToList(), Distribution(graded), usage, new GradingPermissionsResponse(actor.CanRun));
    }

    /// <summary>
    /// Answers in the order of the graded scheme version's targets. A grade's answers are saved together, so their own
    /// timestamps and ids do not give the exam's order. An answer whose target is not in the list goes last.
    /// </summary>
    public static IReadOnlyList<AnswerGrade> InExamOrder(IEnumerable<AnswerGrade> answers, IReadOnlyList<GradableTargetResponse> targets)
    {
        var positions = new Dictionary<(Guid, Guid?), int>();

        for (var index = 0; index < targets.Count; index++)
        {
            positions.TryAdd((targets[index].QuestionId, targets[index].PartId), index);
        }

        return answers.OrderBy(answer => positions.GetValueOrDefault((answer.QuestionId, answer.PartId), int.MaxValue))
            .ThenBy(answer => answer.CreatedAt).ThenBy(answer => answer.Id).ToList();
    }

    /// <summary>Ten percentage bands over graded scripts; 100% falls in the last band.</summary>
    public static IReadOnlyList<MarkBucketResponse> Distribution(IReadOnlyCollection<ScriptGradeRow> graded)
    {
        var buckets = new int[10];

        foreach (var row in graded)
        {
            var percent = row.MaxMarks <= 0 ? 0m : Math.Clamp(row.TotalMarks * 100m / row.MaxMarks, 0m, 100m);
            buckets[Math.Min(9, (int)(percent / 10m))]++;
        }

        return buckets.Select((count, index) => new MarkBucketResponse(
            string.Create(CultureInfo.InvariantCulture, $"{index * 10}-{(index == 9 ? 100 : (index * 10) + 9)}%"), index * 10m, (index + 1) * 10m, count))
            .ToList();
    }

    public static ScriptGradeDetailResponse GradeDetail(
        ScriptGrade grade,
        string? studentName,
        GradingActor actor,
        bool isLate = false,
        IReadOnlyList<GradableTargetResponse>? targets = null)
    {
        ArgumentNullException.ThrowIfNull(grade);
        var answers = InExamOrder(grade.Answers, targets ?? [])
            .Select(answer => new AnswerGradeResponse(answer.QuestionId, answer.PartId, answer.Label, answer.Method.ToString(), answer.Reading,
                answer.ChosenOptions, answer.Score, answer.MaxMarks, answer.Confidence, answer.HasDiagram, answer.PageRefs, answer.NeedsReview,
                answer.ReviewReason, answer.Criteria.OrderBy(item => item.CriterionOrder)
                    .Select(item => new CriterionScoreResponse(item.CriterionOrder, item.Description, item.Score, item.MaxMarks, item.Reason)).ToList()))
            .ToList();

        var audit = new GradingAuditResponse(grade.Provider, grade.Model, grade.PromptVersion, grade.RequestId, grade.InputTokens, grade.OutputTokens,
            grade.EstimatedCostUsd, grade.DurationMs, grade.Attempts);

        var names = new Dictionary<Guid, string>();

        if (studentName is not null)
        {
            names[grade.StudentId] = studentName;
        }

        return new ScriptGradeDetailResponse(ToSummary(ToRow(grade), names) with
        {
            IsLate = isLate
        }, answers, audit, new GradingPermissionsResponse(actor.CanRun));
    }
}
