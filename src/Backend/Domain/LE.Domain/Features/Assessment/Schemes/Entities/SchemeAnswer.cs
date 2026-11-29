using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Schemes.Entities;

/// <summary>
/// The expected answer for one gradable target, stored as typed columns per kind: correct options (MCQ,
/// multi-select, true/false), accepted texts (short text), value and tolerance (numeric) or a model answer (essay).
/// </summary>
public class SchemeAnswer : AssessmentEntity
{
    [SetsRequiredMembers]
    protected SchemeAnswer()
    {
    }

    public Guid SchemeId { get; private set; }
    public Guid QuestionId { get; private set; }
    public Guid? PartId { get; private set; }
    public QuestionType Kind { get; private set; }

    /// <summary>Comma-separated option labels, or True/False.</summary>
    public string? CorrectOptions { get; private set; }

    public bool AllowPartialCredit { get; private set; }

    /// <summary>Accepted texts, one per line.</summary>
    public string? AcceptedAnswers { get; private set; }

    public bool CaseSensitive { get; private set; }
    public decimal? NumericValue { get; private set; }
    public decimal? Tolerance { get; private set; }
    public string? Unit { get; private set; }
    public string? ModelAnswer { get; private set; }

    internal static SchemeAnswer Create(Guid schemeId, GradableTarget target, AnswerDraft draft)
    {
        var answer = new SchemeAnswer { SchemeId = schemeId, QuestionId = target.QuestionId, PartId = target.PartId, Kind = target.Type };
        var label = target.Label;

        switch (target.Type)
        {
            case QuestionType.Mcq:
            case QuestionType.MultiSelect:
                var options = draft.CorrectOptions.Select(option => option.Trim().ToUpperInvariant()).Distinct().ToList();

                if (options.Count == 0 || options.Any(option => !target.OptionLabels.Contains(option)))
                {
                    throw new AssessmentRuleException($"{label}: choose the correct option(s) from the question's options.");
                }

                if (target.Type == QuestionType.Mcq && options.Count != 1)
                {
                    throw new AssessmentRuleException($"{label}: a single-answer question has exactly one correct option.");
                }

                answer.CorrectOptions = string.Join(',', options.Order(StringComparer.Ordinal));
                answer.AllowPartialCredit = target.Type == QuestionType.MultiSelect && draft.AllowPartialCredit;
                break;
            case QuestionType.TrueFalse:
                var value = draft.CorrectOptions.SingleOrDefault()?.Trim();

                if (!string.Equals(value, "True", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(value, "False", StringComparison.OrdinalIgnoreCase))
                {
                    throw new AssessmentRuleException($"{label}: choose True or False.");
                }

                answer.CorrectOptions = string.Equals(value, "True", StringComparison.OrdinalIgnoreCase) ? "True" : "False";
                break;
            case QuestionType.ShortText:
                var accepted = draft.AcceptedAnswers.Select(text => text.Trim()).Where(text => text.Length > 0).Distinct().ToList();

                if (accepted.Count == 0)
                {
                    throw new AssessmentRuleException($"{label}: add at least one accepted answer.");
                }

                answer.AcceptedAnswers = AssessmentText.Required(string.Join('\n', accepted), $"{label} accepted answers", 4000);
                answer.CaseSensitive = draft.CaseSensitive;
                break;
            case QuestionType.Numeric:
                if (draft.NumericValue is null || draft.Tolerance is null or < 0)
                {
                    throw new AssessmentRuleException($"{label}: enter the expected value and a tolerance of zero or more.");
                }

                answer.NumericValue = draft.NumericValue;
                answer.Tolerance = draft.Tolerance;
                answer.Unit = AssessmentText.Optional(draft.Unit, $"{label} unit", 32);
                break;
            case QuestionType.Essay:
                answer.ModelAnswer = AssessmentText.Required(draft.ModelAnswer, $"{label} model answer", 16000);
                break;
            default:
                throw new AssessmentRuleException($"{label}: structured questions are marked through their parts.");
        }

        return answer;
    }
}
