using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

public class Question : AssessmentEntity
{
    public const int StemMaxLength = 8000;

    private readonly List<QuestionPart> _parts = [];
    private readonly List<QuestionOption> _options = [];

    [SetsRequiredMembers]

    protected Question()
    {
    }

    [SetsRequiredMembers]

    internal Question(Guid sectionId)
    {
        SectionId = sectionId;
    }

    public Guid SectionId { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public int Order { get; private set; }
    public QuestionType Type { get; private set; }
    public string Stem { get; private set; } = string.Empty;
    public decimal MaxMarks { get; private set; }
    public IReadOnlyCollection<QuestionPart> Parts => _parts.AsReadOnly();
    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();

    public IEnumerable<QuestionOption> OrderedOptions => _options.OrderBy(option => option.Order);

    public IEnumerable<QuestionPart> TopLevelParts => _parts.Where(part => part.ParentPartId is null).OrderBy(part => part.Order);

    public IEnumerable<QuestionPart> ChildrenOf(Guid partId)
    {
        return _parts.Where(part => part.ParentPartId == partId).OrderBy(part => part.Order);
    }

    /// <summary>Applies a draft, reusing part and option identifiers whose label path is unchanged.</summary>
    internal void Apply(QuestionDraft draft)
    {
        Number = AssessmentText.Required(draft.Number, "Question number", 16);
        Order = draft.Order;
        Type = draft.Type;
        Stem = AssessmentText.Required(draft.Stem, "Question text", StemMaxLength);
        AssessmentText.Marks(draft.MaxMarks, $"Question {Number} marks");
        MaxMarks = draft.MaxMarks;

        if (!Enum.IsDefined(draft.Type))
        {
            throw new AssessmentRuleException("Choose a supported question type.");
        }

        if (draft.Type == QuestionType.Structured)
        {
            if (draft.Parts.Count == 0)
            {
                throw new AssessmentRuleException($"Structured question {Number} needs at least one part.");
            }

            QuestionOption.Replace(_options, Id, null, []);
            ApplyParts(draft.Parts);
            EnsureMarks(TopLevelParts.Sum(part => part.MaxMarks), MaxMarks, $"Question {Number}");
        }
        else
        {
            if (draft.Parts.Count > 0)
            {
                throw new AssessmentRuleException($"Only structured questions have parts (question {Number}).");
            }

            _parts.Clear();
            QuestionOption.Replace(_options, Id, null, QuestionOption.Validate(draft.Type, draft.Options, $"Question {Number}"));
        }
    }

    /// <summary>Gradable targets: the question itself, or each leaf part of a structured question.</summary>
    public IEnumerable<GradableTarget> GradableTargets()
    {
        if (Type != QuestionType.Structured)
        {
            yield return new GradableTarget(Id, null, Number, Type, MaxMarks, OrderedOptions.Select(option => option.Label).ToList());
            yield break;
        }

        foreach (var part in TopLevelParts)
        {
            foreach (var target in LeafTargets(part, Number))
            {
                yield return target;
            }
        }
    }

    private IEnumerable<GradableTarget> LeafTargets(QuestionPart part, string prefix)
    {
        var label = $"{prefix}({part.Label})";
        var children = ChildrenOf(part.Id).ToList();

        if (children.Count == 0)
        {
            yield return new GradableTarget(Id, part.Id, label, part.Type, part.MaxMarks, part.OrderedOptions.Select(option => option.Label).ToList());
            yield break;
        }

        foreach (var child in children)
        {
            foreach (var target in LeafTargets(child, label))
            {
                yield return target;
            }
        }
    }

    private void ApplyParts(IReadOnlyList<PartDraft> drafts)
    {
        var existing = new Dictionary<string, QuestionPart>(StringComparer.OrdinalIgnoreCase);
        Index(TopLevelParts, string.Empty, existing);
        var kept = new List<QuestionPart>();
        AddParts(drafts, null, string.Empty, existing, kept, 0);

        foreach (var removed in _parts.Except(kept).ToList())
        {
            _parts.Remove(removed);
        }
    }

    private void Index(IEnumerable<QuestionPart> parts, string prefix, Dictionary<string, QuestionPart> map)
    {
        foreach (var part in parts)
        {
            var path = prefix + "/" + part.Label;
            map[path] = part;
            Index(ChildrenOf(part.Id), path, map);
        }
    }

    private void AddParts(
        IReadOnlyList<PartDraft> drafts,
        QuestionPart? parent,
        string prefix,
        Dictionary<string, QuestionPart> existing,
        List<QuestionPart> kept,
        int depth)
    {
        if (depth > 2)
        {
            throw new AssessmentRuleException($"Question {Number}: parts can be nested at most three levels deep.");
        }

        var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var order = 0;

        foreach (var draft in drafts)
        {
            var label = AssessmentText.Required(draft.Label, "Part label", 8);

            if (!labels.Add(label))
            {
                throw new AssessmentRuleException($"Question {Number}: part label '{label}' is repeated.");
            }

            var path = prefix + "/" + label;
            var part = existing.GetValueOrDefault(path);

            if (part is null)
            {
                part = new QuestionPart(Id);
                _parts.Add(part);
            }

            part.Apply(draft, parent?.Id, order++, $"Question {Number}({label})");
            kept.Add(part);

            if (draft.Children.Count > 0)
            {
                AddParts(draft.Children, part, path, existing, kept, depth + 1);
                EnsureMarks(draft.Children.Sum(child => child.MaxMarks), part.MaxMarks, $"Question {Number}({label})");
            }
        }
    }

    internal static void EnsureMarks(decimal parts, decimal total, string label)
    {
        if (parts != total)
        {
            throw new AssessmentRuleException($"{label}: part marks add up to {parts} but the question carries {total}.");
        }
    }
}
