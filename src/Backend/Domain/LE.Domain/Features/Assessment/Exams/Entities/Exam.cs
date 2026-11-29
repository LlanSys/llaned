using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.Domain.Features.Assessment.Exams.Events;
using LE.Domain.Features.Assessment.Moderation.Entities;
using LE.Domain.Features.Assessment.Moderation.Enums;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Schemes.Entities;
using LE.Domain.Features.Assessment.Schemes.Enums;
using LE.Domain.Features.Assessment.Schemes.Events;
using LE.Domain.Features.Assessment.Sections.Entities;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Assessment.Exams.Entities;

/// <summary>
/// Aggregate root of an exam: sections, questions, versioned marking schemes and the moderation log.
/// Questions and marks change only in Draft or ChangesRequested; after publishing, schemes change only by revision.
/// </summary>
public class Exam : AssessmentEntity, IHasDomainEvents
{
    public const int TitleMaxLength = 200;

    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<ExamSection> _sections = [];
    private readonly List<MarkingScheme> _schemes = [];
    private readonly List<ModerationEvent> _moderationEvents = [];

    [SetsRequiredMembers]

    protected Exam()
    {
    }

    public Guid CourseOfferingId { get; private set; }
    public Guid TermId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public ExamKind Kind { get; private set; }
    public string? Instructions { get; private set; }
    public int DurationMinutes { get; private set; }
    public DateOnly? ScheduledOn { get; private set; }
    public decimal TotalMarks { get; private set; }
    public ExamStatus Status { get; private set; }

    /// <summary>Incremented on every change; shown to clients so they can tell when an exam moved on.</summary>
    public int Revision { get; private set; }

    public int CurrentSchemeVersion { get; private set; }
    public IReadOnlyCollection<ExamSection> Sections => _sections.AsReadOnly();
    public IReadOnlyCollection<MarkingScheme> Schemes => _schemes.AsReadOnly();
    public IReadOnlyCollection<ModerationEvent> ModerationEvents => _moderationEvents.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public IEnumerable<ExamSection> OrderedSections => _sections.OrderBy(section => section.Order).ThenBy(section => section.CreatedAt);

    public bool IsEditable => Status is ExamStatus.Draft or ExamStatus.ChangesRequested;

    public MarkingScheme? CurrentScheme => _schemes.FirstOrDefault(scheme => scheme.Version == CurrentSchemeVersion);

    public static Exam Create(
        Guid courseOfferingId,
        Guid termId,
        string title,
        ExamKind kind,
        string? instructions,
        int durationMinutes,
        DateOnly? scheduledOn)
    {
        if (courseOfferingId == Guid.Empty || termId == Guid.Empty)
        {
            throw new AssessmentRuleException("Choose a course offering.");
        }

        var exam = new Exam { CourseOfferingId = courseOfferingId, TermId = termId, Status = ExamStatus.Draft };
        exam.SetDetails(title, kind, instructions, durationMinutes, scheduledOn);
        return exam;
    }

    public void UpdateDetails(string title, ExamKind kind, string? instructions, int durationMinutes, DateOnly? scheduledOn)
    {
        EnsureEditable();
        SetDetails(title, kind, instructions, durationMinutes, scheduledOn);
        Touch();
    }

    public ExamSection AddSection(string title, string? instructions, int? requiredAnswers)
    {
        EnsureEditable();
        var order = _sections.Count == 0 ? 1 : _sections.Max(section => section.Order) + 1;
        var section = new ExamSection(Id, order, AssessmentText.Required(title, "Section title", 200),
            AssessmentText.Optional(instructions, "Section instructions", 2000), requiredAnswers);
        _sections.Add(section);
        Recalculate();
        return section;
    }

    public void UpdateSection(Guid sectionId, int order, string title, string? instructions, int? requiredAnswers)
    {
        EnsureEditable();
        var section = FindSection(sectionId);
        section.Update(order, AssessmentText.Required(title, "Section title", 200),
            AssessmentText.Optional(instructions, "Section instructions", 2000), requiredAnswers);
        section.EnsureChoiceRule();
        Recalculate();
    }

    public void RemoveSection(Guid sectionId)
    {
        EnsureEditable();
        _sections.Remove(FindSection(sectionId));
        Recalculate();
    }

    public Question AddQuestion(Guid sectionId, QuestionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureEditable();
        var section = FindSection(sectionId);
        var question = new Question(section.Id);
        question.Apply(draft);
        EnsureUniqueNumber(question);
        section.AddQuestion(question);
        Recalculate();
        return question;
    }

    public Question UpdateQuestion(Guid questionId, QuestionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureEditable();
        var question = FindQuestion(questionId);
        question.Apply(draft);
        EnsureUniqueNumber(question);
        Recalculate();
        return question;
    }

    public void RemoveQuestion(Guid questionId)
    {
        EnsureEditable();
        var question = FindQuestion(questionId);
        _sections.Single(section => section.Id == question.SectionId).RemoveQuestion(question);
        Recalculate();
    }

    public IReadOnlyList<GradableTarget> GradableTargets()
    {
        return OrderedSections.SelectMany(section => section.OrderedQuestions).SelectMany(question => question.GradableTargets()).ToList();
    }

    /// <summary>Creates or replaces the draft scheme (version 1) while the exam is editable.</summary>
    public MarkingScheme SaveDraftScheme(SchemeDraft draft, string actorId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureEditable();
        var scheme = CurrentScheme;

        if (scheme is null)
        {
            scheme = new MarkingScheme(Id, 1, null, actorId, now);
            _schemes.Add(scheme);
            CurrentSchemeVersion = 1;
        }

        scheme.Replace(draft, GradableTargets());
        Touch();
        return scheme;
    }

    public void SubmitForModeration(string actorId, string? comment, DateTimeOffset now)
    {
        if (!IsEditable)
        {
            throw new AssessmentRuleException("Only a draft or returned exam can be submitted for moderation.");
        }

        EnsureStructure();
        Status = ExamStatus.InModeration;
        Log(ModerationAction.Submitted, actorId, comment, now);
        RaiseDomainEvent(new ExamSubmittedForModerationEvent(Id, CourseOfferingId, actorId, now));
    }

    public void Approve(string actorId, string? comment, DateTimeOffset now)
    {
        EnsureStatus(ExamStatus.InModeration, "Only an exam in moderation can be approved.");
        Status = ExamStatus.Approved;
        Log(ModerationAction.Approved, actorId, comment, now);
        RaiseDomainEvent(new ExamApprovedEvent(Id, CourseOfferingId, actorId, now));
    }

    public void RequestChanges(string actorId, string comment, DateTimeOffset now)
    {
        EnsureStatus(ExamStatus.InModeration, "Only an exam in moderation can be returned.");
        var text = AssessmentText.Required(comment, "A comment", 4000);
        Status = ExamStatus.ChangesRequested;
        Log(ModerationAction.ChangesRequested, actorId, text, now);
        RaiseDomainEvent(new ExamChangesRequestedEvent(Id, CourseOfferingId, actorId, text, now));
    }

    public void Publish(string actorId, DateTimeOffset now)
    {
        EnsureStatus(ExamStatus.Approved, "Only an approved exam can be published.");
        var scheme = CurrentScheme ?? throw new AssessmentRuleException("Add a marking scheme before publishing.");
        EnsureCovers(scheme);
        scheme.Activate();
        Status = ExamStatus.Published;
        Log(ModerationAction.Published, actorId, null, now);
        RaiseDomainEvent(new ExamPublishedEvent(Id, CourseOfferingId, scheme.Version, now));
    }

    /// <summary>Creates scheme version N+1 from the draft, supersedes version N, and records the reason.</summary>
    public MarkingScheme ReviseScheme(SchemeDraft draft, string reason, string actorId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureStatus(ExamStatus.Published, "Only a published exam's scheme is revised; edit the draft scheme instead.");
        var text = AssessmentText.Required(reason, "A reason", MarkingScheme.ReasonMaxLength);
        var previous = CurrentScheme ?? throw new AssessmentRuleException("This exam has no active scheme.");
        var scheme = new MarkingScheme(Id, previous.Version + 1, text, actorId, now);
        scheme.Replace(draft, GradableTargets());
        EnsureCovers(scheme);
        previous.Supersede();
        scheme.Activate();
        _schemes.Add(scheme);
        CurrentSchemeVersion = scheme.Version;
        Log(ModerationAction.SchemeRevised, actorId, text, now);
        RaiseDomainEvent(new MarkingSchemeRevisedEvent(Id, scheme.Version, text, now));
        return scheme;
    }

    public void Archive(string actorId, string? comment, DateTimeOffset now)
    {
        if (Status is ExamStatus.Archived)
        {
            throw new AssessmentRuleException("This exam is already archived.");
        }

        Status = ExamStatus.Archived;
        Log(ModerationAction.Archived, actorId, comment, now);
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private void SetDetails(string title, ExamKind kind, string? instructions, int durationMinutes, DateOnly? scheduledOn)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new AssessmentRuleException("Choose a supported exam kind.");
        }

        if (durationMinutes is < 1 or > 1440)
        {
            throw new AssessmentRuleException("Duration must be between 1 and 1440 minutes.");
        }

        Title = AssessmentText.Required(title, "Exam title", TitleMaxLength);
        Kind = kind;
        Instructions = AssessmentText.Optional(instructions, "Instructions", 4000);
        DurationMinutes = durationMinutes;
        ScheduledOn = scheduledOn;
    }

    private void EnsureStructure()
    {
        if (!_sections.Any(section => section.Questions.Count > 0))
        {
            throw new AssessmentRuleException("Add at least one question before submitting.");
        }

        foreach (var section in _sections)
        {
            section.EnsureChoiceRule();
        }
    }

    private void EnsureCovers(MarkingScheme scheme)
    {
        var missing = scheme.MissingTargets(GradableTargets());

        if (missing.Count > 0)
        {
            throw new AssessmentRuleException($"The marking scheme does not cover: {string.Join(", ", missing)}.");
        }
    }

    private void EnsureEditable()
    {
        if (!IsEditable)
        {
            throw new AssessmentRuleException("Questions and marks can change only while the exam is a draft or returned for changes.");
        }
    }

    private void EnsureStatus(ExamStatus status, string message)
    {
        if (Status != status)
        {
            throw new AssessmentRuleException(message);
        }
    }

    private void EnsureUniqueNumber(Question question)
    {
        var duplicate = _sections.SelectMany(section => section.Questions)
            .Any(other => other.Id != question.Id && string.Equals(other.Number, question.Number, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            throw new AssessmentRuleException($"Question number {question.Number} is already used in this exam.");
        }
    }

    private ExamSection FindSection(Guid sectionId)
    {
        return _sections.FirstOrDefault(section => section.Id == sectionId)
            ?? throw new AssessmentRuleException("Section not found in this exam.");
    }

    private Question FindQuestion(Guid questionId)
    {
        return _sections.SelectMany(section => section.Questions).FirstOrDefault(question => question.Id == questionId)
            ?? throw new AssessmentRuleException("Question not found in this exam.");
    }

    private void Recalculate()
    {
        TotalMarks = _sections.Sum(section => section.AvailableMarks);
        CurrentScheme?.Prune(GradableTargets());
        Touch();
    }

    private void Touch()
    {
        Revision++;
    }

    private void Log(ModerationAction action, string actorId, string? comment, DateTimeOffset now)
    {
        _moderationEvents.Add(new ModerationEvent(Id, action, actorId, AssessmentText.Optional(comment, "Comment", 4000), now,
            action is ModerationAction.Published or ModerationAction.SchemeRevised ? CurrentSchemeVersion : null));
        Touch();
    }
}
