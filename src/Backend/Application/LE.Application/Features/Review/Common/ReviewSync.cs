using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Grading.Review;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Entities;
using MediatR;

namespace LE.Application.Features.Review.Common;

/// <summary>
/// Creates a graded batch's review and, while its marks can still change, brings it up to date. Intake says which
/// scripts belong to the batch and whose they are; Grading adds the suggested marks. Safe to run at any time and by
/// several people at once: whoever saves second reads what the first one saved and carries on.
/// </summary>
internal static class ReviewSync
{
    private const int MaxAttempts = 4;
    private const string ReadyForGrading = "ReadyForGrading";

    /// <summary>Returns the tracked review, or null when the batch has not been graded.</summary>
    public static async Task<BatchReview?> EnsureAsync(IReviewUnitOfWork unit, ISender sender, Guid batchId, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var review = await unit.Batches.LoadForBatchAsync(batchId, cancellationToken).ConfigureAwait(false);

                if (review is { CanEditMarks: false })
                {
                    return review;
                }

                var (current, changed) = await ApplyAsync(unit, sender, review, batchId, cancellationToken).ConfigureAwait(false);

                if (changed)
                {
                    await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
                }

                return current;
            }
            catch (ReviewConflictException) when (attempt < MaxAttempts)
            {
                // Someone else saved first; their version is loaded next time round.
            }
        }
    }

    /// <summary>Whether intake has finished with every script in the batch.</summary>
    public static bool IsIntakeFinished(BatchForGrading batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        return batch.Status == ReadyForGrading;
    }

    /// <summary>A script as intake and grading see it now; null when intake no longer has it or the exam is gone.</summary>
    public static async Task<ScriptReviewSource?> SourceAsync(ISender sender, Guid batchId, Guid scriptId, CancellationToken cancellationToken)
    {
        var batch = (await sender.Send(new GetScriptsForGradingQuery(batchId, [scriptId]), cancellationToken).ConfigureAwait(false)).Data;
        var script = batch?.Scripts.FirstOrDefault(item => item.ScriptId == scriptId);

        if (batch is null || script is null)
        {
            return null;
        }

        var scheme = (await sender.Send(new GetMarkingSchemeForGradingQuery(batch.ExamId, batch.SchemeVersion), cancellationToken).ConfigureAwait(false)).Data;
        var grades = (await sender.Send(new GetGradesForReviewQuery(batchId, [scriptId]), cancellationToken).ConfigureAwait(false)).Data;
        return scheme is null ? null : ToSource(scheme, script, grades?.Grades.FirstOrDefault(grade => grade.ScriptId == scriptId));
    }

    private static async Task<(BatchReview? Review, bool Changed)> ApplyAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        BatchReview? review,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        var grades = (await sender.Send(new GetGradesForReviewQuery(batchId), cancellationToken).ConfigureAwait(false)).Data;

        if (grades is null || (review is null && !grades.HasFinishedRun))
        {
            return (review, false);
        }

        var batch = (await sender.Send(new GetScriptsForGradingQuery(batchId), cancellationToken).ConfigureAwait(false)).Data;
        var scheme = batch is null
            ? null
            : (await sender.Send(new GetMarkingSchemeForGradingQuery(batch.ExamId, batch.SchemeVersion), cancellationToken).ConfigureAwait(false)).Data;

        if (batch is null || scheme is null)
        {
            return (review, false);
        }

        // Intake keeps the version the batch was sat with; a regrade can use a later one.
        var schemeVersion = grades.Grades.Select(grade => grade.SchemeVersion).Append(batch.SchemeVersion).Max();
        var isNew = review is null;

        if (review is null)
        {
            review = BatchReview.Create(batch.BatchId, batch.ExamId, batch.CourseOfferingId, schemeVersion);
            var planned = await unit.Batches.FirstOrDefaultAsync(query => query
                .Where(item => item.ExamId == batch.ExamId && item.CourseOfferingId == batch.CourseOfferingId && item.SecondMarkingPlannedAt != null)
                .OrderByDescending(item => item.SecondMarkingPlannedAt), cancellationToken).ConfigureAwait(false);

            if (planned is not null)
            {
                review.CopySecondMarkingFrom(planned);
            }

            await unit.Batches.CreateAsync(review, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<ScriptReview> existing = isNew ? [] : await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
        var byScript = existing.ToDictionary(item => item.ScriptId);
        var gradeByScript = grades.Grades.ToDictionary(item => item.ScriptId);
        var changed = false;

        foreach (var script in batch.Scripts)
        {
            var source = ToSource(scheme, script, gradeByScript.GetValueOrDefault(script.ScriptId));

            if (byScript.TryGetValue(script.ScriptId, out var known))
            {
                changed |= known.Sync(source);
            }
            else
            {
                await unit.Scripts.CreateAsync(ScriptReview.Create(review.Id, source), cancellationToken).ConfigureAwait(false);
                changed = true;
            }
        }

        // While intake is still working, a script it has taken back may return, so nothing is left out yet.
        if (IsIntakeFinished(batch))
        {
            var ready = batch.Scripts.Select(script => script.ScriptId).ToHashSet();

            foreach (var gone in existing.Where(item => !ready.Contains(item.ScriptId)))
            {
                changed |= gone.Exclude();
            }
        }

        if (changed && !isNew)
        {
            review.RecordScriptsChanged(schemeVersion);
        }

        return (review, changed || isNew);
    }

    private static ScriptReviewSource ToSource(MarkingSchemeForGrading scheme, ScriptForGrading script, GradeForReview? grade)
    {
        var suggestions = grade is { IsUsable: true } ? grade.Answers.ToDictionary(answer => (answer.QuestionId, answer.PartId)) : [];
        var answers = scheme.Targets.Select(target =>
        {
            var suggestion = suggestions.GetValueOrDefault((target.QuestionId, target.PartId));
            return new AnswerReviewSource(target.QuestionId, target.PartId, target.Label, target.MaxMarks, suggestion?.Score, suggestion?.IsFlagged == true);
        }).ToList();

        // The exam's own total allows for sections where students answer only some of the questions.
        var maxMarks = scheme.TotalMarks > 0m ? scheme.TotalMarks : answers.Sum(answer => answer.MaxMarks);
        return new ScriptReviewSource(script.ScriptId, script.StudentId, script.RegistrationNumber, script.PageCount, grade?.GradeId,
            grade?.SchemeVersion ?? scheme.SchemeVersion, maxMarks, answers);
    }
}
