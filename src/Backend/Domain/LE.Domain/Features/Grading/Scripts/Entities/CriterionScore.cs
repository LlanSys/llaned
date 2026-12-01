using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Grading.Common;

namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>
/// One rubric criterion's score. The criterion is identified by its order within the target's rubric in the graded
/// scheme version (schemes are immutable once active), with its description kept for the record.
/// </summary>
public class CriterionScore : GradingEntity
{
    public const int DescriptionMaxLength = 500;
    public const int ReasonMaxLength = 600;

    [SetsRequiredMembers]
    protected CriterionScore()
    {
    }

    [SetsRequiredMembers]
    internal CriterionScore(Guid answerGradeId, CriterionScoreDraft draft)
    {
        AnswerGradeId = answerGradeId;
        CriterionOrder = draft.Order;
        Description = GradingText.Clip(draft.Description, DescriptionMaxLength);
        MaxMarks = GradingText.Marks(Math.Max(0m, draft.MaxMarks));
        Score = GradingText.Marks(Math.Clamp(draft.Score, 0m, MaxMarks));
        Reason = GradingText.Clip(draft.Reason, ReasonMaxLength);
    }

    public Guid AnswerGradeId
    {
        get; private set;
    }
    public int CriterionOrder
    {
        get; private set;
    }
    public string Description { get; private set; } = string.Empty;
    public decimal Score
    {
        get; private set;
    }
    public decimal MaxMarks
    {
        get; private set;
    }
    public string Reason { get; private set; } = string.Empty;
}
