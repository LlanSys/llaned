using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>Builds the second marking read models. Every mark a person may not see yet is left out here, on the server.</summary>
internal static class SecondMarkingViews
{
    /// <summary>The side the actor may speak for: the first side needs the right to mark the course.</summary>
    public static MarkingSide? SideOf(BatchReview review, OfferingAccessResponse? offering, ReviewActor actor, SecondMarking marking)
    {
        var side = review.SideOf(actor.UserId, marking);
        var capability = side == MarkingSide.First ? ReviewCapability.Mark : ReviewCapability.SecondMark;
        return side is not null && ReviewAccessRules.Allows(actor, offering, capability) ? side : null;
    }

    /// <summary>Whether the script's next step is the actor's.</summary>
    public static bool WaitsFor(BatchReview review, OfferingAccessResponse? offering, ReviewActor actor, SecondMarking marking)
    {
        if (review.Status != BatchReviewStatus.InSecondMarking || !ReviewAccessRules.Allows(actor, offering, ReviewCapability.SecondMark))
        {
            return false;
        }

        return marking.Status switch
        {
            SecondMarkingStatus.Open => review.IsSecondMarker(actor.UserId),
            SecondMarkingStatus.WithThirdMarker => review.IsThirdMarker(actor.UserId),
            SecondMarkingStatus.Differs => SideOf(review, offering, actor, marking) is { } side && side != marking.ProposedBy,
            _ => false
        };
    }

    public static SecondMarkingPlanResponse Plan(
        BatchReview review,
        OfferingAccessResponse? offering,
        ReviewActor actor,
        IReadOnlyList<ScriptReview> scripts,
        IReadOnlyList<SecondMarking> markings,
        IReadOnlyDictionary<Guid, string> names)
    {
        var byScript = markings.ToDictionary(marking => marking.ScriptReviewId);
        var rows = scripts.Where(script => byScript.ContainsKey(script.Id)).Select(script =>
        {
            var marking = byScript[script.Id];
            var (hideFirst, hideSecond) = Hidden(review, actor, marking);
            return new SecondMarkingSummaryResponse(script.Id, script.RegistrationNumber, names.GetValueOrDefault(script.StudentId),
                marking.Status.ToString(), marking.Outcome.ToString(), marking.MaxMarks, hideFirst ? null : marking.FirstTotal,
                hideSecond ? null : marking.SecondTotal, marking.SettledTotal, WaitsFor(review, offering, actor, marking));
        }).ToList();

        var canPlan = ReviewAccessRules.Allows(actor, offering, ReviewCapability.PlanSecondMarking)
            && (review.CanEditMarks || review.Status == BatchReviewStatus.InSecondMarking);

        return new SecondMarkingPlanResponse(review.SecondMarkingScope.ToString(), review.SecondMarkingTolerance, review.SecondMarkerId,
            review.ThirdMarkerId, canPlan, review.HidesMarksFrom(actor.UserId), rows);
    }

    public static async Task<SecondMarkingDetailResponse> DetailAsync(
        IReviewUnitOfWork unit,
        ISender sender,
        BatchReview review,
        ScriptReview script,
        SecondMarking marking,
        OfferingAccessResponse? offering,
        ReviewActor actor,
        CancellationToken cancellationToken)
    {
        var titles = await ReviewViews.ExamTitlesAsync(sender, [review.ExamId], cancellationToken).ConfigureAwait(false);
        var names = await ReviewViews.StudentNamesAsync(sender, review.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var scheme = (await sender.Send(new GetMarkingSchemeForGradingQuery(review.ExamId, review.SchemeVersion), cancellationToken).ConfigureAwait(false)).Data?.Scheme;

        var chosen = (await unit.SecondMarkings.ListAsync(query => query.Where(item => item.BatchReviewId == review.Id && !item.IsSuperseded)
            .Select(item => item.ScriptReviewId), cancellationToken).ConfigureAwait(false)).ToHashSet();

        var ordered = ReviewViews.InOrder(await unit.Scripts.ListAsync(query => query.Where(item => item.BatchReviewId == review.Id && !item.IsExcluded),
            cancellationToken).ConfigureAwait(false)).Select(item => item.Id).Where(chosen.Contains).ToList();

        var position = ordered.IndexOf(script.Id);
        var (hideFirst, hideSecond) = Hidden(review, actor, marking);
        var questions = script.Answers.ToDictionary(answer => answer.Id, answer => (answer.QuestionId, answer.PartId));

        var answers = marking.Marks.OrderBy(mark => mark.AnswerOrder).Select(mark =>
        {
            var question = questions.GetValueOrDefault(mark.AnswerReviewId);
            var modelAnswer = scheme?.Answers.FirstOrDefault(item => (item.QuestionId, item.PartId) == question);
            var criteria = (scheme?.Criteria ?? []).Where(item => (item.QuestionId, item.PartId) == question).OrderBy(item => item.Order)
                .Select(item => new SecondMarkCriterionResponse(item.Description, item.MaxMarks)).ToList();

            return new SecondMarkResponse(mark.AnswerReviewId, mark.Label, mark.MaxMarks, hideFirst ? null : mark.FirstMark,
                hideSecond ? null : mark.Mark, hideSecond ? null : mark.Comment, mark.ProposedMark, mark.SettledMark, Expected(modelAnswer), criteria);
        }).ToList();

        var canAct = review.Status == BatchReviewStatus.InSecondMarking && ReviewAccessRules.Allows(actor, offering, ReviewCapability.SecondMark);
        var side = canAct && marking.Status == SecondMarkingStatus.Differs ? SideOf(review, offering, actor, marking) : null;

        return new SecondMarkingDetailResponse(script.Id, review.Id, ReviewOutcome.VersionOf(marking), titles.GetValueOrDefault(review.ExamId) ?? "Exam",
            offering?.CourseCode ?? string.Empty, script.RegistrationNumber, names.GetValueOrDefault(script.StudentId), marking.Status.ToString(),
            marking.Outcome.ToString(), script.PageCount, marking.MaxMarks, marking.TolerancePercent, hideFirst ? null : marking.FirstTotal,
            hideSecond ? null : marking.SecondTotal, marking.SettledTotal, marking.MarkerId, marking.ProposedBy?.ToString(), marking.Reason,
            marking.SettledBy, marking.SettledAt, answers,
            CanMark: canAct && marking.Status == SecondMarkingStatus.Open && review.IsSecondMarker(actor.UserId),
            CanPropose: side is not null,
            CanAccept: side is not null && marking.ProposedBy is { } proposer && proposer != side,
            CanSendToThirdMarker: side is not null && review.ThirdMarkerId is not null,
            CanDecide: canAct && marking.Status == SecondMarkingStatus.WithThirdMarker && review.IsThirdMarker(actor.UserId),
            position > 0 ? ordered[position - 1] : null, position >= 0 && position < ordered.Count - 1 ? ordered[position + 1] : null);
    }

    /// <summary>Until a script is finished, its second marker cannot see the first marks and nobody else the second marks.</summary>
    private static (bool First, bool Second) Hidden(BatchReview review, ReviewActor actor, SecondMarking marking)
    {
        if (marking.Status != SecondMarkingStatus.Open)
        {
            return (false, false);
        }

        var isMarker = review.IsSecondMarker(actor.UserId);
        return (isMarker, !isMarker);
    }

    private static string? Expected(LE.SharedKernel.Features.Assessment.Schemes.Dtos.SchemeAnswerResponse? answer)
    {
        if (answer is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(answer.ModelAnswer))
        {
            return answer.ModelAnswer;
        }

        if (answer.CorrectOptions.Count > 0)
        {
            return string.Join(", ", answer.CorrectOptions);
        }

        if (answer.AcceptedAnswers.Count > 0)
        {
            return string.Join(" / ", answer.AcceptedAnswers);
        }

        return answer.NumericValue is { } value
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{value:0.######} {answer.Unit}").TrimEnd()
            : null;
    }
}
