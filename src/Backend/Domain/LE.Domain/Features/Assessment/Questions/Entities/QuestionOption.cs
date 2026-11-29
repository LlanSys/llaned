using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

/// <summary>A labelled choice (A, B, C…) of a multiple-choice question or part.</summary>
public class QuestionOption : AssessmentEntity
{
    public const int MaxOptions = 10;

    [SetsRequiredMembers]

    protected QuestionOption()
    {
    }

    [SetsRequiredMembers]

    private QuestionOption(Guid? questionId, Guid? partId)
    {
        QuestionId = questionId;
        PartId = partId;
    }

    public Guid? QuestionId { get; private set; }
    public Guid? PartId { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public int Order { get; private set; }

    internal static IReadOnlyList<string> Validate(QuestionType type, IReadOnlyList<string> options, string label)
    {
        var texts = options.Select(option => option?.Trim() ?? string.Empty).Where(option => option.Length > 0).ToList();

        if (type is QuestionType.Mcq or QuestionType.MultiSelect)
        {
            if (texts.Count < 2 || texts.Count > MaxOptions)
            {
                throw new AssessmentRuleException($"{label}: multiple-choice needs between 2 and {MaxOptions} options.");
            }

            if (texts.Any(text => text.Length > 1000))
            {
                throw new AssessmentRuleException($"{label}: an option cannot exceed 1000 characters.");
            }

            return texts;
        }

        if (texts.Count > 0)
        {
            throw new AssessmentRuleException($"{label}: only multiple-choice questions have options.");
        }

        return [];
    }

    internal static void Replace(List<QuestionOption> current, Guid? questionId, Guid? partId, IReadOnlyList<string> texts)
    {
        for (var index = 0; index < texts.Count; index++)
        {
            var label = ((char)('A' + index)).ToString();
            var option = current.FirstOrDefault(item => item.Label == label);

            if (option is null)
            {
                option = new QuestionOption(questionId, partId) { Label = label };
                current.Add(option);
            }

            option.Text = texts[index];
            option.Order = index;
        }

        current.RemoveAll(item => item.Order >= texts.Count || texts.Count == 0);
    }
}
