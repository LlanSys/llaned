using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

/// <summary>A sub-part of a structured question, for example 1(a) or 1(b)(i).</summary>
public class QuestionPart : AssessmentEntity
{
    private readonly List<QuestionOption> _options = [];

    [SetsRequiredMembers]

    protected QuestionPart()
    {
    }

    [SetsRequiredMembers]

    internal QuestionPart(Guid questionId)
    {
        QuestionId = questionId;
    }

    public Guid QuestionId { get; private set; }
    public Guid? ParentPartId { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public int Order { get; private set; }
    public string Stem { get; private set; } = string.Empty;
    public decimal MaxMarks { get; private set; }
    public QuestionType Type { get; private set; }
    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();

    public IEnumerable<QuestionOption> OrderedOptions => _options.OrderBy(option => option.Order);

    internal void Apply(PartDraft draft, Guid? parentPartId, int order, string label)
    {
        if (draft.Type == QuestionType.Structured || !Enum.IsDefined(draft.Type))
        {
            throw new AssessmentRuleException($"{label}: choose a non-structured part type.");
        }

        Label = draft.Label.Trim();
        ParentPartId = parentPartId;
        Order = order;
        Stem = AssessmentText.Required(draft.Stem, $"{label} text", Question.StemMaxLength);
        AssessmentText.Marks(draft.MaxMarks, $"{label} marks");
        MaxMarks = draft.MaxMarks;
        Type = draft.Type;
        var options = draft.Children.Count > 0 ? [] : QuestionOption.Validate(draft.Type, draft.Options, label);
        QuestionOption.Replace(_options, null, Id, options);
    }
}
