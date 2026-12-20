using System.Reflection;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.Domain.Features.Assessment.Exams.Events;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Domain.Features.Assessment.Schemes.Entities;
using LE.Domain.Features.Assessment.Schemes.Enums;
using LE.Domain.Features.Assessment.Schemes.Events;

namespace LE.Tests.Unit.Features.Assessment;

public sealed class ExamInvariantTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ChoiceSectionsNeedMoreQuestionsThanRequiredAnswersWithEqualMarks()
    {
        var exam = NewExam();
        var section = exam.AddSection("Section B", null, 2);
        exam.AddQuestion(section.Id, Short("1", 10));
        exam.AddQuestion(section.Id, Short("2", 10));

        Assert.Throws<AssessmentRuleException>(() => exam.SubmitForModeration("lead", null, Now));

        exam.AddQuestion(section.Id, Short("3", 10));
        Assert.Equal(20, exam.TotalMarks);

        exam.UpdateQuestion(exam.Sections.Single().Questions.Last().Id, Short("3", 5));
        Assert.Throws<AssessmentRuleException>(() => exam.UpdateSection(section.Id, 1, "Section B", null, 2));
    }

    [Fact]
    public void StructuredPartsMustSumToTheQuestionAndNestAtMostThreeLevels()
    {
        var exam = NewExam();
        var section = exam.AddSection("Section A", null, null);

        Assert.Throws<AssessmentRuleException>(() => exam.AddQuestion(section.Id, Structured("1", 10, Part("a", 4), Part("b", 4))));
        Assert.Throws<AssessmentRuleException>(() => exam.AddQuestion(section.Id, Structured("1", 2,
            Part("a", 2, Part("i", 2, Part("x", 2, Part("y", 2)))))));

        var question = exam.AddQuestion(section.Id, Structured("1", 10, Part("a", 4), Part("b", 6, Part("i", 3), Part("ii", 3))));

        Assert.Equal(3, question.GradableTargets().Count());
        Assert.Equal(10, exam.TotalMarks);
        Assert.Throws<AssessmentRuleException>(() => exam.AddQuestion(section.Id, Short("1", 2)));
    }

    [Fact]
    public void ChoiceLabelsFollowTheirOrderHoweverTheyWereLoaded()
    {
        var exam = NewExam();
        var section = exam.AddSection("Section A", null, null);
        var question = exam.AddQuestion(section.Id, Mcq("1"));

        // The database returns child rows in no particular order.
        var field = typeof(Question).GetField("_options", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((List<QuestionOption>)field.GetValue(question)!).Reverse();

        var labels = Assert.Single(question.GradableTargets()).OptionLabels;
        Assert.True(labels.Count > 1);
        Assert.Equal(labels.Order(StringComparer.Ordinal), labels);
    }

    [Fact]
    public void WorkflowMovesThroughModerationAndLocksPublishedExams()
    {
        var (exam, mcq, essay) = ReadyExam();

        Assert.Throws<AssessmentRuleException>(() => exam.Approve("moderator", null, Now));
        exam.SubmitForModeration("lead", null, Now);
        Assert.Equal(ExamStatus.InModeration, exam.Status);
        Assert.Throws<AssessmentRuleException>(() => exam.AddQuestion(exam.Sections.Single().Id, Short("9", 1)));
        Assert.Throws<AssessmentRuleException>(() => exam.RequestChanges("moderator", " ", Now));

        exam.RequestChanges("moderator", "Clarify question 2.", Now);
        Assert.Equal(ExamStatus.ChangesRequested, exam.Status);
        Assert.True(exam.IsEditable);

        exam.SubmitForModeration("lead", "Clarified.", Now);
        exam.Approve("moderator", null, Now);
        Assert.Throws<AssessmentRuleException>(() => exam.UpdateDetails("Changed", ExamKind.Cat, null, 60, null));

        exam.Publish("officer", Now);
        Assert.Equal(ExamStatus.Published, exam.Status);
        Assert.Equal(SchemeStatus.Active, exam.CurrentScheme!.Status);
        Assert.Contains(exam.DomainEvents, item => item is ExamPublishedEvent);
        Assert.Equal(5, exam.ModerationEvents.Count);
        Assert.Throws<AssessmentRuleException>(() => exam.RemoveQuestion(mcq.Id));
        Assert.Throws<AssessmentRuleException>(() => exam.SaveDraftScheme(Scheme(mcq, essay, "B"), "lead", Now));
    }

    [Fact]
    public void PublishingRequiresASchemeCoveringEveryTargetAndRubricsMatchingMarks()
    {
        var exam = NewExam();
        var section = exam.AddSection("Section A", null, null);
        var mcq = exam.AddQuestion(section.Id, Mcq("1"));
        var essay = exam.AddQuestion(section.Id, Essay("2", 10));

        exam.SaveDraftScheme(new SchemeDraft([Answer(mcq.Id, ["A"])], []), "lead", Now);
        Assert.Contains("2", Assert.Single(exam.CurrentScheme!.MissingTargets(exam.GradableTargets())), StringComparison.Ordinal);

        Assert.Throws<AssessmentRuleException>(() => exam.SaveDraftScheme(
            new SchemeDraft([Answer(mcq.Id, ["A"]), Model(essay.Id)], [new CriterionDraft(essay.Id, null, "Argument", 6, null)]),
            "lead",
            Now));

        Assert.Throws<AssessmentRuleException>(() => exam.SaveDraftScheme(new SchemeDraft([Answer(mcq.Id, ["Z"])], []), "lead", Now));

        exam.SubmitForModeration("lead", null, Now);
        exam.Approve("moderator", null, Now);
        Assert.Throws<AssessmentRuleException>(() => exam.Publish("officer", Now));
        Assert.Equal(ExamStatus.Approved, exam.Status);
    }

    [Fact]
    public void RevisingAPublishedSchemeCreatesANewVersionWithAReason()
    {
        var (exam, mcq, essay) = ReadyExam();
        Assert.Throws<AssessmentRuleException>(() => exam.ReviseScheme(Scheme(mcq, essay, "B"), "Key error", "lead", Now));
        exam.SubmitForModeration("lead", null, Now);
        exam.Approve("moderator", null, Now);
        exam.Publish("officer", Now);

        Assert.Throws<AssessmentRuleException>(() => exam.ReviseScheme(Scheme(mcq, essay, "B"), " ", "lead", Now));
        var revised = exam.ReviseScheme(Scheme(mcq, essay, "B"), "Option B is the correct key.", "lead", Now);

        Assert.Equal(2, revised.Version);
        Assert.Equal(2, exam.CurrentSchemeVersion);
        Assert.Equal("Option B is the correct key.", revised.Reason);
        Assert.Equal(SchemeStatus.Active, revised.Status);
        Assert.Equal(SchemeStatus.Superseded, exam.Schemes.Single(item => item.Version == 1).Status);
        Assert.Contains(exam.DomainEvents, item => item is MarkingSchemeRevisedEvent);
    }

    private static (Exam Exam, Question Mcq, Question Essay) ReadyExam()
    {
        var exam = NewExam();
        var section = exam.AddSection("Section A", null, null);
        var mcq = exam.AddQuestion(section.Id, Mcq("1"));
        var essay = exam.AddQuestion(section.Id, Essay("2", 10));
        exam.SaveDraftScheme(Scheme(mcq, essay, "A"), "lead", Now);
        return (exam, mcq, essay);
    }

    private static Exam NewExam()
    {
        return Exam.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "CAT 1", ExamKind.Cat, null, 60, null);
    }

    private static SchemeDraft Scheme(Question mcq, Question essay, string key)
    {
        return new SchemeDraft(
            [Answer(mcq.Id, [key]), Model(essay.Id)],
            [new CriterionDraft(essay.Id, null, "Argument", 6, null), new CriterionDraft(essay.Id, null, "Evidence", 4, null)]);
    }

    private static AnswerDraft Answer(Guid questionId, IReadOnlyList<string> options)
    {
        return new AnswerDraft(questionId, null, options, false, [], false, null, null, null, null);
    }

    private static AnswerDraft Model(Guid questionId)
    {
        return new AnswerDraft(questionId, null, [], false, [], false, null, null, null, "A balanced argument with evidence.");
    }

    private static QuestionDraft Mcq(string number)
    {
        return new QuestionDraft(number, 1, QuestionType.Mcq, "Pick one.", 2, ["Alpha", "Beta", "Gamma"], []);
    }

    private static QuestionDraft Essay(string number, decimal marks)
    {
        return new QuestionDraft(number, 2, QuestionType.Essay, "Discuss.", marks, [], []);
    }

    private static QuestionDraft Short(string number, decimal marks)
    {
        return new QuestionDraft(number, 1, QuestionType.ShortText, "Define.", marks, [], []);
    }

    private static QuestionDraft Structured(string number, decimal marks, params PartDraft[] parts)
    {
        return new QuestionDraft(number, 1, QuestionType.Structured, "Answer the parts.", marks, [], parts);
    }

    private static PartDraft Part(string label, decimal marks, params PartDraft[] children)
    {
        return new PartDraft(label, "Part stem.", marks, QuestionType.ShortText, [], children);
    }
}
