using System.Globalization;
using LE.Application.Features.Grading.Common;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// Turns the model's readings into answer grades. Objective targets are scored in code; essay targets take the
/// model's criterion scores, each clamped to its maximum and summed. Anything missing or out of range is flagged.
/// </summary>
public static class GradeAssembler
{
    public const string MissingReading = "The model returned no reading for this answer.";

    public static IReadOnlyList<AnswerGradeDraft> Assemble(
        IReadOnlyList<GradingTarget> targets,
        IReadOnlyList<ModelAnswerReading> readings,
        GradingPolicy policy)
    {
        return AssembleMatched(targets, ReadingLabels.Match(targets, readings), policy, MissingReading);
    }

    /// <summary>Grades readings already matched to their targets by position; a target without one is flagged with the reason.</summary>
    public static IReadOnlyList<AnswerGradeDraft> AssembleMatched(
        IReadOnlyList<GradingTarget> targets,
        IReadOnlyList<ModelAnswerReading?> matched,
        GradingPolicy policy,
        string missingReason)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(matched);
        ArgumentNullException.ThrowIfNull(policy);

        return targets.Select((target, index) => matched[index] is { } reading ? Grade(target, reading, policy) : Missing(target, missingReason))
            .ToList();
    }

    /// <summary>Every target unscored and flagged with the same reason, for example after a refusal.</summary>
    public static IReadOnlyList<AnswerGradeDraft> Unscored(IReadOnlyList<GradingTarget> targets, string reason)
    {
        ArgumentNullException.ThrowIfNull(targets);
        return targets.Select(target => Missing(target, reason)).ToList();
    }

    private static AnswerGradeDraft Grade(GradingTarget target, ModelAnswerReading reading, GradingPolicy policy)
    {
        var reasons = new List<string>();

        if (ReviewRules.Evaluate(policy, reading) is { } review)
        {
            reasons.Add(review);
        }

        decimal score;
        IReadOnlyList<CriterionScoreDraft> criteria = [];
        string? chosen = null;

        if (target.UsesRubric)
        {
            criteria = ScoreCriteria(target, reading, reasons);
            score = Math.Min(target.MaxMarks, criteria.Sum(item => item.Score));
        }
        else
        {
            var options = target.Kind is GradingTargetKind.Mcq or GradingTargetKind.MultiSelect
                ? ObjectiveScorer.Options(reading.ChosenOptions, reading.Transcription, target.OptionLabels)
                : reading.ChosenOptions;

            chosen = options.Count == 0 ? null : string.Join(",", options);
            score = reading.Unreadable ? 0m : ObjectiveScorer.Score(target, options, reading.Transcription);
        }

        var pages = reading.PageRefs.Count == 0 ? null : string.Join(",", reading.PageRefs.Select(page => page.ToString(CultureInfo.InvariantCulture)));
        return new AnswerGradeDraft(target.QuestionId, target.PartId, target.Label, target.UsesRubric ? GradingMethod.Model : GradingMethod.Deterministic,
            reading.Transcription, chosen, score, target.MaxMarks, reading.Confidence, reading.HasDiagram, pages, reasons.Count > 0,
            reasons.Count == 0 ? null : string.Join(" ", reasons), criteria);
    }

    private static List<CriterionScoreDraft> ScoreCriteria(GradingTarget target, ModelAnswerReading reading, List<string> reasons)
    {
        var scores = new List<CriterionScoreDraft>();

        for (var index = 0; index < target.Criteria.Count; index++)
        {
            var criterion = target.Criteria[index];
            var number = index + 1;
            var given = reading.Criteria.FirstOrDefault(item => item.Criterion == number);

            if (given is null)
            {
                reasons.Add(string.Create(CultureInfo.InvariantCulture, $"Criterion {number} was not scored."));
                scores.Add(new CriterionScoreDraft(criterion.Order, criterion.Description, 0m, criterion.MaxMarks, "Not scored."));
                continue;
            }

            if (given.Score > criterion.MaxMarks || given.Score < 0m)
            {
                reasons.Add(string.Create(CultureInfo.InvariantCulture, $"Criterion {number} was scored outside 0 to {criterion.MaxMarks:0.##}."));
            }

            scores.Add(new CriterionScoreDraft(criterion.Order, criterion.Description, Math.Clamp(given.Score, 0m, criterion.MaxMarks),
                criterion.MaxMarks, given.Reason));
        }

        return scores;
    }

    private static AnswerGradeDraft Missing(GradingTarget target, string reason)
    {
        var criteria = target.UsesRubric
            ? target.Criteria.Select(item => new CriterionScoreDraft(item.Order, item.Description, 0m, item.MaxMarks, "Not scored.")).ToList()
            : [];

        return new AnswerGradeDraft(target.QuestionId, target.PartId, target.Label, target.UsesRubric ? GradingMethod.Model : GradingMethod.Deterministic,
            null, null, 0m, target.MaxMarks, 0m, false, null, true, reason, criteria);
    }
}
