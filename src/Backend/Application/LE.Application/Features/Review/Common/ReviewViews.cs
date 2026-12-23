using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Assessment.Intake;
using LE.Application.Features.Grading.Review;
using LE.Application.Features.Intake.Grading;
using LE.Application.Features.Intake.Review;
using LE.Application.Features.Review.SecondMarkings;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Offline.Enums;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Common;

/// <summary>Loads reviews with their row-level check and builds the read models shared by review handlers.</summary>
internal static class ReviewViews
{
    public const string BatchNotFound = "Batch not found.";
    public const string ScriptNotFound = "Script not found.";

    public static async Task<(BatchReview? Review, OfferingAccessResponse? Offering, AppError? Problem)> LoadBatchAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        ReviewActor actor,
        Guid batchReviewId,
        ReviewCapability capability,
        CancellationToken cancellationToken)
    {
        var review = await unit.Batches.LoadAsync(batchReviewId, cancellationToken).ConfigureAwait(false);

        if (review is null)
        {
            return (null, null, AppError.NotFound(BatchNotFound));
        }

        var offering = await OfferingAsync(sender, review.CourseOfferingId, actor, cancellationToken).ConfigureAwait(false);
        var problem = Check(actor, offering, capability, BatchNotFound) ?? CheckFirstMarker(review, actor, capability);
        return problem is null ? (review, offering, null) : (null, null, problem);
    }

    public static async Task<(ScriptReview? Script, BatchReview? Review, OfferingAccessResponse? Offering, AppError? Problem)> LoadScriptAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        ReviewActor actor,
        Guid scriptReviewId,
        ReviewCapability capability,
        CancellationToken cancellationToken)
    {
        var script = await unit.Scripts.LoadAsync(scriptReviewId, cancellationToken).ConfigureAwait(false);

        if (script is null)
        {
            return (null, null, null, AppError.NotFound(ScriptNotFound));
        }

        var review = await unit.Batches.LoadAsync(script.BatchReviewId, cancellationToken).ConfigureAwait(false);

        if (review is null)
        {
            return (null, null, null, AppError.NotFound(ScriptNotFound));
        }

        var offering = await OfferingAsync(sender, review.CourseOfferingId, actor, cancellationToken).ConfigureAwait(false);
        var problem = Check(actor, offering, capability, ScriptNotFound) ?? CheckFirstMarker(review, actor, capability);
        return problem is null ? (script, review, offering, null) : (null, null, null, problem);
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

    public static async Task<OfferingAccessResponse?> OfferingAsync(ISender sender, Guid offeringId, ReviewActor actor, CancellationToken cancellationToken)
    {
        var map = await OfferingsAsync(sender, [offeringId], actor.UserId, cancellationToken).ConfigureAwait(false);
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

    public static async Task<IReadOnlyDictionary<Guid, BatchSitting>> SittingsAsync(ISender sender, IReadOnlyCollection<Guid> batchIds, CancellationToken cancellationToken)
    {
        if (batchIds.Count == 0)
        {
            return new Dictionary<Guid, BatchSitting>();
        }

        var response = await sender.Send(new GetBatchSittingsQuery(batchIds), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.BatchId);
    }

    public static ReviewBatchSummaryResponse Summary(
        BatchReview review,
        OfferingAccessResponse? offering,
        string? examTitle,
        BatchSitting? sitting,
        ReviewActor actor,
        bool isContributor,
        bool waitsInSecondMarking,
        int scripts,
        int approved,
        int flagged)
    {
        ArgumentNullException.ThrowIfNull(review);

        var waiting = waitsInSecondMarking || (review.Status == BatchReviewStatus.InModeration && !isContributor
            && !review.IsBarredFromModerating(actor.UserId) && ReviewAccessRules.Allows(actor, offering, ReviewCapability.Moderate));

        return new ReviewBatchSummaryResponse(review.Id, review.BatchId, examTitle ?? "Exam", offering?.CourseCode ?? string.Empty,
            offering?.CourseTitle ?? string.Empty, offering?.TermName ?? string.Empty, offering?.GroupCode ?? string.Empty, sitting?.Source,
            sitting?.SittingDate, sitting?.Venue, sitting?.DueAt, review.Status.ToString(), scripts, approved,
            review.HidesMarksFrom(actor.UserId) ? 0 : flagged, waiting, review.SubmittedAt, review.ReleasedAt);
    }

    public static ReviewPermissionsResponse Permissions(BatchReview review, OfferingAccessResponse? offering, ReviewActor actor)
    {
        ArgumentNullException.ThrowIfNull(review);
        ArgumentNullException.ThrowIfNull(actor);

        var moderates = ReviewAccessRules.Allows(actor, offering, ReviewCapability.Moderate);
        var helpedMark = review.IsBarredFromModerating(actor.UserId);
        var marksFirst = !review.IsSecondMarker(actor.UserId) && !review.IsThirdMarker(actor.UserId);
        return new ReviewPermissionsResponse(marksFirst && ReviewAccessRules.Allows(actor, offering, ReviewCapability.Mark), moderates && !helpedMark,
            ReviewAccessRules.Allows(actor, offering, ReviewCapability.Release), ReviewAccessRules.Allows(actor, offering, ReviewCapability.Reopen),
            moderates && helpedMark);
    }

    /// <summary>Scripts in the order lecturers work through them.</summary>
    public static IOrderedEnumerable<ScriptReview> InOrder(IEnumerable<ScriptReview> scripts)
    {
        return scripts.OrderBy(script => script.RegistrationNumber, StringComparer.OrdinalIgnoreCase).ThenBy(script => script.Id);
    }

    public static async Task<ReviewBatchDetailResponse> BatchDetailAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        BatchReview review,
        OfferingAccessResponse? offering,
        ReviewActor actor,
        CancellationToken cancellationToken)
    {
        var scripts = InOrder(await unit.Scripts.ListAsync(query => query.Where(script => script.BatchReviewId == review.Id && !script.IsExcluded),
            cancellationToken).ConfigureAwait(false)).ToList();

        var flags = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchReviewId == review.Id && !script.IsExcluded)
            .SelectMany(script => script.Answers)
            .Where(answer => answer.IsFlagged && answer.Decision == AnswerDecision.Pending)
            .Select(answer => new { answer.Id, answer.ScriptReviewId, answer.QuestionId, answer.PartId, answer.Label, answer.AnswerOrder }),
            cancellationToken).ConfigureAwait(false);

        var names = await StudentNamesAsync(sender, review.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var titles = await ExamTitlesAsync(sender, [review.ExamId], cancellationToken).ConfigureAwait(false);
        var sittings = await SittingsAsync(sender, [review.BatchId], cancellationToken).ConfigureAwait(false);
        var late = await LateScriptsAsync(sender, review.BatchId, cancellationToken).ConfigureAwait(false);
        var grades = (await sender.Send(new GetGradesForReviewQuery(review.BatchId), cancellationToken).ConfigureAwait(false)).Data?.Grades
            .ToDictionary(grade => grade.ScriptId) ?? [];

        // The second marker marks blind, so nothing that shows or hints at a mark leaves the server for them.
        var hidden = review.HidesMarksFrom(actor.UserId);
        var sample = hidden ? [] : review.CurrentSample.ToDictionary(item => item.ScriptReviewId);
        var byId = scripts.ToDictionary(script => script.Id);

        var rows = scripts.Select(script => new ReviewScriptSummaryResponse(script.Id, script.RegistrationNumber, names.GetValueOrDefault(script.StudentId),
            script.Status.ToString(), hidden ? 0m : script.TotalMarks, script.MaxMarks, hidden ? 0 : script.UnsettledFlagCount,
            hidden ? 0 : script.MissingCount, late.Contains(script.ScriptId), !hidden && HasNewGrade(script, grades.GetValueOrDefault(script.ScriptId)),
            sample.ContainsKey(script.Id))).ToList();

        var flagged = hidden ? [] : flags
            .OrderBy(flag => scripts.FindIndex(script => script.Id == flag.ScriptReviewId)).ThenBy(flag => flag.AnswerOrder)
            .Select(flag =>
            {
                var script = byId[flag.ScriptReviewId];
                var grade = grades.GetValueOrDefault(script.ScriptId);
                var reason = grade?.GradeId == script.SourceGradeId
                    ? grade?.Answers.FirstOrDefault(answer => answer.QuestionId == flag.QuestionId && answer.PartId == flag.PartId)?.FlagReason
                    : null;

                return new ReviewFlagResponse(flag.ScriptReviewId, flag.Id, script.RegistrationNumber, names.GetValueOrDefault(script.StudentId), flag.Label, reason);
            }).ToList();

        var moderation = scripts.Where(script => sample.ContainsKey(script.Id)).Select(script =>
        {
            var item = sample[script.Id];
            return new ModerationSampleResponse(script.Id, script.RegistrationNumber, names.GetValueOrDefault(script.StudentId), script.TotalMarks,
                script.MaxMarks, item.Verdict.ToString(), item.Comment, item.IsAdded);
        }).ToList();

        var markings = await unit.SecondMarkings.ListAsync(query => query.Where(marking => marking.BatchReviewId == review.Id && !marking.IsSuperseded),
            cancellationToken).ConfigureAwait(false);

        var plan = SecondMarkingViews.Plan(review, offering, actor, scripts, markings, names);
        var summary = Summary(review, offering, titles.GetValueOrDefault(review.ExamId), sittings.GetValueOrDefault(review.BatchId), actor,
            review.IsContributor(actor.UserId), plan.Scripts.Any(item => item.WaitsForYou), scripts.Count, scripts.Count(script => script.IsApproved), scripts.Count(script => script.UnsettledFlagCount > 0));

        // Copies held on devices: collected, and either active or expired with changes still to sync.
        var copies = await unit.OfflineCheckouts.ListAsync(query => query.Where(checkout => checkout.BatchReviewId == review.Id && checkout.DeviceId != null
            && (checkout.Status == OfflineCheckoutStatus.Active || checkout.Status == OfflineCheckoutStatus.Expired)).Select(checkout => checkout.UserId),
            cancellationToken).ConfigureAwait(false);

        return new ReviewBatchDetailResponse(summary, ReviewOutcome.VersionOf(review), hidden ? null : review.ReturnComment, rows, flagged, moderation,
            Permissions(review, offering, actor))
        {
            SecondMarking = plan,
            OfflineCopies = copies.Count,
            MyOfflineCopies = copies.Count(userId => string.Equals(userId, actor.UserId, StringComparison.OrdinalIgnoreCase))
        };
    }

    public static async Task<ReviewScriptDetailResponse> ScriptDetailAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        ScriptReview script,
        BatchReview review,
        OfferingAccessResponse? offering,
        ReviewActor actor,
        CancellationToken cancellationToken)
    {
        var details = await ScriptDetailsAsync(unit, sender, [script], review, offering, actor, cancellationToken).ConfigureAwait(false);
        return details[0];
    }

    /// <summary>Several scripts of one batch, reading what they share (names, grades, order) once.</summary>
    public static async Task<IReadOnlyList<ReviewScriptDetailResponse>> ScriptDetailsAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        IReadOnlyList<ScriptReview> scripts,
        BatchReview review,
        OfferingAccessResponse? offering,
        ReviewActor actor,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        ArgumentNullException.ThrowIfNull(review);

        if (scripts.Count == 0)
        {
            return [];
        }

        var scriptIds = scripts.Select(script => script.ScriptId).ToList();
        var currentGrades = ((await sender.Send(new GetGradesForReviewQuery(review.BatchId, scriptIds), cancellationToken).ConfigureAwait(false)).Data?.Grades ?? [])
            .GroupBy(grade => grade.ScriptId).ToDictionary(group => group.Key, group => group.First());

        var names = await StudentNamesAsync(sender, review.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var titles = await ExamTitlesAsync(sender, [review.ExamId], cancellationToken).ConfigureAwait(false);
        var late = await LateScriptsAsync(sender, review.BatchId, cancellationToken).ConfigureAwait(false);
        var permissions = Permissions(review, offering, actor);
        var sample = review.CurrentSample.ToDictionary(item => item.ScriptReviewId);

        var ordered = InOrder(await unit.Scripts.ListAsync(query => query.Where(item => item.BatchReviewId == review.Id && !item.IsExcluded),
            cancellationToken).ConfigureAwait(false)).Select(item => item.Id).ToList();

        var details = new List<ReviewScriptDetailResponse>(scripts.Count);

        foreach (var script in scripts)
        {
            var current = currentGrades.GetValueOrDefault(script.ScriptId);
            var source = script.SourceGradeId is not { } gradeId ? null
                : current?.GradeId == gradeId ? current
                : (await sender.Send(new GetGradeForReviewQuery(gradeId), cancellationToken).ConfigureAwait(false)).Data;

            // A moderator steps through the sample; everyone else through the whole batch.
            var others = review.Status == BatchReviewStatus.InModeration && permissions.CanModerate && sample.ContainsKey(script.Id)
                ? ordered.Where(sample.ContainsKey).ToList()
                : ordered;

            var position = others.IndexOf(script.Id);
            var mine = sample.GetValueOrDefault(script.Id);

            var answers = script.Answers.Where(answer => !answer.IsDeleted).OrderBy(answer => answer.AnswerOrder).Select(answer =>
            {
                var grade = source?.Answers.FirstOrDefault(item => item.QuestionId == answer.QuestionId && item.PartId == answer.PartId);
                return new ReviewAnswerResponse(answer.Id, answer.Label, answer.MaxMarks, answer.SuggestedMark, answer.IsFlagged, grade?.FlagReason,
                    answer.FinalMark, answer.Decision.ToString(), answer.InternalReason, answer.StudentComment, grade?.Reading, grade?.ChosenOptions,
                    grade?.Confidence, grade?.PageRefs,
                    (grade?.Criteria ?? []).Select(item => new ReviewCriterionResponse(item.Description, item.Score, item.MaxMarks, item.Reason)).ToList());
            }).ToList();

            details.Add(new ReviewScriptDetailResponse(script.Id, review.Id, ReviewOutcome.VersionOf(script), ReviewOutcome.VersionOf(review),
                review.Status.ToString(), titles.GetValueOrDefault(review.ExamId) ?? "Exam", offering?.CourseCode ?? string.Empty, script.RegistrationNumber,
                names.GetValueOrDefault(script.StudentId), script.Status.ToString(), late.Contains(script.ScriptId), script.IsLocked, HasNewGrade(script, current),
                answers.All(answer => answer.SuggestedMark is null), script.TotalMarks, script.MaxMarks, script.PageCount, answers,
                position > 0 ? others[position - 1] : null, position >= 0 && position < others.Count - 1 ? others[position + 1] : null,
                mine?.Verdict.ToString(), mine?.Comment, permissions));
        }

        return details;
    }

    private static bool HasNewGrade(ScriptReview script, GradeForReview? current)
    {
        return !script.IsLocked && current is not null && current.GradeId != script.SourceGradeId;
    }

    private static AppError? Check(ReviewActor actor, OfferingAccessResponse? offering, ReviewCapability capability, string notFound)
    {
        // Reviews on offerings the actor cannot see are hidden, matching Grading's 404 rule.
        if (!ReviewAccessRules.Allows(actor, offering, ReviewCapability.View))
        {
            return AppError.NotFound(notFound);
        }

        return ReviewAccessRules.Allows(actor, offering, capability) ? null : AppError.Forbidden("You cannot do this on this course.");
    }

    /// <summary>
    /// Refuses first marking to a second or third marker before anything else is checked, so no message about the marks
    /// or suggestions can reach them.
    /// </summary>
    private static AppError? CheckFirstMarker(BatchReview review, ReviewActor actor, ReviewCapability capability)
    {
        return capability == ReviewCapability.Mark && (review.IsSecondMarker(actor.UserId) || review.IsThirdMarker(actor.UserId))
            ? AppError.Forbidden(BatchReview.NotFirstMarker)
            : null;
    }

    public static async Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(ISender sender, Guid offeringId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingRosterQuery(offeringId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).GroupBy(item => item.StudentId).ToDictionary(group => group.Key, group => group.First().FullName);
    }

    private static async Task<IReadOnlySet<Guid>> LateScriptsAsync(ISender sender, Guid batchId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetLateScriptsForGradingQuery(batchId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToHashSet();
    }
}
