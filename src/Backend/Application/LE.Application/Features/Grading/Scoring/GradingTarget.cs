using LE.SharedKernel.Features.Assessment.Schemes.Dtos;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// One gradable target with what grading needs: label, kind, marks, stem, option labels, the scheme answer and the
/// rubric criteria in order. Essays are scored by rubric; every other kind is scored in code against the scheme.
/// </summary>
public sealed record GradingTarget(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    GradingTargetKind Kind,
    decimal MaxMarks,
    string Stem,
    IReadOnlyList<string> OptionLabels,
    SchemeAnswerResponse? Answer,
    IReadOnlyList<RubricCriterionResponse> Criteria)
{
    public bool UsesRubric => Kind == GradingTargetKind.Essay;
}
