using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Domain.Features.Assessment.Schemes.Enums;

namespace LE.Domain.Features.Assessment.Schemes.Entities;

/// <summary>Versioned marking scheme. Active and superseded versions are immutable.</summary>
public class MarkingScheme : AssessmentEntity
{
    public const int ReasonMaxLength = 1000;

    private readonly List<SchemeAnswer> _answers = [];
    private readonly List<RubricCriterion> _criteria = [];

    [SetsRequiredMembers]

    protected MarkingScheme()
    {
    }

    [SetsRequiredMembers]

    internal MarkingScheme(Guid examId, int version, string? reason, string authorId, DateTimeOffset now)
    {
        ExamId = examId;
        Version = version;
        Reason = reason;
        AuthoredBy = authorId;
        AuthoredAt = now;
        Status = SchemeStatus.Draft;
    }

    public Guid ExamId { get; private set; }
    public int Version { get; private set; }
    public string? Reason { get; private set; }
    public string AuthoredBy { get; private set; } = string.Empty;
    public DateTimeOffset AuthoredAt { get; private set; }
    public SchemeStatus Status { get; private set; }
    public IReadOnlyCollection<SchemeAnswer> Answers => _answers.AsReadOnly();
    public IReadOnlyCollection<RubricCriterion> Criteria => _criteria.AsReadOnly();

    internal void Replace(SchemeDraft draft, IReadOnlyList<GradableTarget> targets)
    {
        if (Status != SchemeStatus.Draft)
        {
            throw new AssessmentRuleException("Only a draft scheme can be edited. Revise the scheme to change it.");
        }

        _answers.Clear();
        _criteria.Clear();

        foreach (var answer in draft.Answers)
        {
            var target = Find(targets, answer.QuestionId, answer.PartId);

            if (_answers.Any(item => item.QuestionId == answer.QuestionId && item.PartId == answer.PartId))
            {
                throw new AssessmentRuleException($"{target.Label}: the scheme has more than one answer.");
            }

            _answers.Add(SchemeAnswer.Create(Id, target, answer));
        }

        foreach (var group in draft.Criteria.GroupBy(criterion => (criterion.QuestionId, criterion.PartId)))
        {
            var target = Find(targets, group.Key.QuestionId, group.Key.PartId);
            var order = 0;

            foreach (var criterion in group)
            {
                _criteria.Add(RubricCriterion.Create(Id, target, criterion, order++));
            }

            var sum = _criteria.Where(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId).Sum(item => item.MaxMarks);

            if (sum != target.MaxMarks)
            {
                throw new AssessmentRuleException($"{target.Label}: rubric criteria add up to {sum} but the target carries {target.MaxMarks}.");
            }
        }
    }

    /// <summary>Drops entries whose target no longer exists or changed type.</summary>
    internal void Prune(IReadOnlyList<GradableTarget> targets)
    {
        if (Status != SchemeStatus.Draft)
        {
            return;
        }

        bool Valid(Guid questionId, Guid? partId, QuestionType type)
        {
            return targets.Any(target => target.QuestionId == questionId && target.PartId == partId && target.Type == type);
        }

        _answers.RemoveAll(answer => !Valid(answer.QuestionId, answer.PartId, answer.Kind));
        _criteria.RemoveAll(criterion => !targets.Any(target => target.QuestionId == criterion.QuestionId && target.PartId == criterion.PartId));
    }

    /// <summary>Returns the labels of targets that the scheme does not fully cover.</summary>
    public IReadOnlyList<string> MissingTargets(IReadOnlyList<GradableTarget> targets)
    {
        ArgumentNullException.ThrowIfNull(targets);
        var missing = new List<string>();

        foreach (var target in targets)
        {
            var hasAnswer = _answers.Any(answer => answer.QuestionId == target.QuestionId && answer.PartId == target.PartId);
            var criteria = _criteria.Where(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId).ToList();

            if (target.Type == QuestionType.Essay ? !hasAnswer || criteria.Count == 0 : !hasAnswer)
            {
                missing.Add(target.Label);
            }
        }

        return missing;
    }

    internal void Activate()
    {
        Status = SchemeStatus.Active;
    }

    internal void Supersede()
    {
        Status = SchemeStatus.Superseded;
    }

    private static GradableTarget Find(IReadOnlyList<GradableTarget> targets, Guid questionId, Guid? partId)
    {
        return targets.FirstOrDefault(target => target.QuestionId == questionId && target.PartId == partId)
            ?? throw new AssessmentRuleException("The scheme refers to a question or part that is not in this exam.");
    }
}
