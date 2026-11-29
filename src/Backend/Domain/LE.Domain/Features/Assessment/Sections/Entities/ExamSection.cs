using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Entities;

namespace LE.Domain.Features.Assessment.Sections.Entities;

/// <summary>A group of questions. RequiredAnswers set means "answer any N of the M questions".</summary>
public class ExamSection : AssessmentEntity
{
    private readonly List<Question> _questions = [];

    [SetsRequiredMembers]

    protected ExamSection()
    {
    }

    [SetsRequiredMembers]

    internal ExamSection(Guid examId, int order, string title, string? instructions, int? requiredAnswers)
    {
        ExamId = examId;
        Order = order;
        Title = title;
        Instructions = instructions;
        RequiredAnswers = requiredAnswers;
    }

    public Guid ExamId { get; private set; }
    public int Order { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Instructions { get; private set; }

    /// <summary>Null when every question is compulsory; otherwise the N in "answer any N of M".</summary>
    public int? RequiredAnswers { get; private set; }

    public IReadOnlyCollection<Question> Questions => _questions.AsReadOnly();

    public IEnumerable<Question> OrderedQuestions => _questions.OrderBy(question => question.Order).ThenBy(question => question.Number);

    /// <summary>Marks a candidate can earn in this section.</summary>
    public decimal AvailableMarks => RequiredAnswers is { } required && _questions.Count > 0
        ? _questions[0].MaxMarks * required
        : _questions.Sum(question => question.MaxMarks);

    internal void Update(int order, string title, string? instructions, int? requiredAnswers)
    {
        Order = order;
        Title = title;
        Instructions = instructions;
        RequiredAnswers = requiredAnswers;
    }

    internal void AddQuestion(Question question)
    {
        _questions.Add(question);
    }

    internal void RemoveQuestion(Question question)
    {
        _questions.Remove(question);
    }

    /// <summary>Checks the choice rule against the questions: 1 ≤ N &lt; M and equal marks per question.</summary>
    public void EnsureChoiceRule()
    {
        if (RequiredAnswers is not { } required)
        {
            return;
        }

        if (required < 1 || required >= _questions.Count)
        {
            throw new AssessmentRuleException(
                $"Section '{Title}': answer {required} of {_questions.Count} needs at least {required + 1} questions.");
        }

        if (_questions.Select(question => question.MaxMarks).Distinct().Count() > 1)
        {
            throw new AssessmentRuleException(
                $"Section '{Title}': every question in an \"answer any {required}\" section must carry the same marks.");
        }
    }
}
