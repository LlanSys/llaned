using LE.Application.Features.Assessment.Grading;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>Builds the gradable targets of one scheme version from the named Assessment read.</summary>
public static class GradingTargets
{
    public static IReadOnlyList<GradingTarget> Build(MarkingSchemeForGrading scheme)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        var targets = new List<GradingTarget>();

        foreach (var target in scheme.Targets)
        {
            if (!Enum.TryParse<GradingTargetKind>(target.Type, true, out var kind) || !Enum.IsDefined(kind))
            {
                continue;
            }

            var stem = scheme.Anchors.FirstOrDefault(anchor => anchor.QuestionId == target.QuestionId && anchor.PartId == target.PartId)?.Stem
                ?? string.Empty;

            var answer = scheme.Scheme.Answers.FirstOrDefault(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId);
            var criteria = scheme.Scheme.Criteria.Where(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId)
                .OrderBy(item => item.Order).ToList();

            if (kind == GradingTargetKind.Essay && criteria.Count == 0)
            {
                // A scheme always gives an essay criteria; this keeps an older scheme gradable as one overall criterion.
                criteria = [new RubricCriterionResponse(target.QuestionId, target.PartId, 0, "Overall answer against the model answer.",
                    target.MaxMarks, null)];
            }

            targets.Add(new GradingTarget(target.QuestionId, target.PartId, target.Label, kind, target.MaxMarks, stem, target.OptionLabels,
                answer, criteria));
        }

        return targets;
    }
}
