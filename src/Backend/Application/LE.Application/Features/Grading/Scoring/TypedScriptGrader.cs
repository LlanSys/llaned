using LE.Application.Features.Grading.Common;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// A typed script read from its PDF text layer (PdfText at full confidence) whose targets are all objective can be
/// scored from the transcription with no model call, when Grading:SkipModelForTypedObjective allows it.
/// </summary>
public static class TypedScriptGrader
{
    public const string TextLayerExtractor = "PdfText";

    public static IReadOnlyList<AnswerGradeDraft>? TryGrade(IReadOnlyList<GradingTarget> targets, ScriptForGrading script, GradingPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(policy);

        if (!policy.SkipModelForTypedObjective || targets.Count == 0 || targets.Any(target => target.UsesRubric)
            || !string.Equals(script.Extractor, TextLayerExtractor, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var drafts = new List<AnswerGradeDraft>();

        foreach (var target in targets)
        {
            var answer = script.Answers.FirstOrDefault(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId);

            if (answer is null || answer.Confidence < 1m)
            {
                return null;
            }

            var options = target.Kind is GradingTargetKind.Mcq or GradingTargetKind.MultiSelect
                ? ObjectiveScorer.Options([], answer.Text, target.OptionLabels)
                : [];

            var score = ObjectiveScorer.Score(target, options, answer.Text);
            drafts.Add(new AnswerGradeDraft(target.QuestionId, target.PartId, target.Label, GradingMethod.Deterministic, answer.Text,
                options.Count == 0 ? null : string.Join(",", options), score, target.MaxMarks, 1m, false, answer.PageRefs, false, null, []));
        }

        return drafts;
    }
}
