using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Grading.Common;
using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>The grade for one gradable target: what was read, the score, its confidence and any review flag.</summary>
public class AnswerGrade : GradingEntity
{
    public const int LabelMaxLength = 40;
    public const int ReadingMaxLength = 8000;
    public const int ChosenOptionsMaxLength = 100;
    public const int PageRefsMaxLength = 200;
    public const int ReviewReasonMaxLength = 300;

    private readonly List<CriterionScore> _criteria = [];

    [SetsRequiredMembers]
    protected AnswerGrade()
    {
    }

    [SetsRequiredMembers]
    internal AnswerGrade(Guid scriptGradeId, AnswerGradeDraft draft)
    {
        ScriptGradeId = scriptGradeId;
        QuestionId = draft.QuestionId;
        PartId = draft.PartId;
        Label = GradingText.Clip(draft.Label, LabelMaxLength);
        Method = draft.Method;
        Reading = GradingText.ClipOptional(draft.Reading, ReadingMaxLength);
        ChosenOptions = GradingText.ClipOptional(draft.ChosenOptions, ChosenOptionsMaxLength);
        MaxMarks = GradingText.Marks(Math.Max(0m, draft.MaxMarks));
        Score = GradingText.Marks(Math.Clamp(draft.Score, 0m, MaxMarks));
        Confidence = Math.Round(Math.Clamp(draft.Confidence, 0m, 1m), 4);
        HasDiagram = draft.HasDiagram;
        PageRefs = GradingText.ClipOptional(draft.PageRefs, PageRefsMaxLength);
        NeedsReview = draft.NeedsReview;
        ReviewReason = draft.NeedsReview ? GradingText.ClipOptional(draft.ReviewReason, ReviewReasonMaxLength) : null;
        _criteria.AddRange(draft.Criteria.OrderBy(item => item.Order).Select(item => new CriterionScore(Id, item)));
    }

    public Guid ScriptGradeId
    {
        get; private set;
    }
    public Guid QuestionId
    {
        get; private set;
    }
    public Guid? PartId
    {
        get; private set;
    }
    public string Label { get; private set; } = string.Empty;
    public GradingMethod Method
    {
        get; private set;
    }
    public string? Reading
    {
        get; private set;
    }
    public string? ChosenOptions
    {
        get; private set;
    }
    public decimal Score
    {
        get; private set;
    }
    public decimal MaxMarks
    {
        get; private set;
    }
    public decimal Confidence
    {
        get; private set;
    }
    public bool HasDiagram
    {
        get; private set;
    }
    public string? PageRefs
    {
        get; private set;
    }
    public bool NeedsReview
    {
        get; private set;
    }
    public string? ReviewReason
    {
        get; private set;
    }

    public IReadOnlyCollection<CriterionScore> Criteria => _criteria.AsReadOnly();
}
