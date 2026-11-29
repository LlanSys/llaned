using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Domain.Features.Assessment.Schemes.Entities;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Moderation.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;

namespace LE.Application.Features.Assessment.Common;

internal static class AssessmentMapping
{
    public static ExamSummaryResponse ToSummary(this Exam exam, OfferingAccessResponse? offering)
    {
        return new ExamSummaryResponse(exam.Id, exam.CourseOfferingId, offering?.CourseCode ?? string.Empty, offering?.CourseTitle ?? string.Empty,
            offering?.TermName ?? string.Empty, offering?.GroupCode ?? string.Empty, exam.Title, exam.Kind.ToString(), exam.Status.ToString(),
            exam.TotalMarks, exam.ScheduledOn, exam.CurrentSchemeVersion, exam.Revision);
    }

    public static ExamDetailResponse ToDetail(this Exam exam, OfferingAccessResponse? offering, AssessmentActor actor)
    {
        var can = new ExamPermissionsResponse(
            ExamAccessRules.Allows(actor, offering, ExamCapability.Author),
            ExamAccessRules.Allows(actor, offering, ExamCapability.Moderate),
            ExamAccessRules.Allows(actor, offering, ExamCapability.Publish));
        var sections = exam.OrderedSections.Select(section => new SectionResponse(section.Id, section.Order, section.Title, section.Instructions,
            section.RequiredAnswers, section.AvailableMarks, section.OrderedQuestions.Select(ToResponse).ToList())).ToList();
        var targets = exam.GradableTargets().Select(target => new GradableTargetResponse(target.QuestionId, target.PartId, target.Label,
            target.Type.ToString(), target.MaxMarks, target.OptionLabels)).ToList();
        var log = exam.ModerationEvents.OrderBy(item => item.At).ThenBy(item => item.CreatedAt)
            .Select(item => new ModerationEventResponse(item.Action.ToString(), item.ActorId, item.Comment, item.At, item.SchemeVersion)).ToList();
        return new ExamDetailResponse(exam.ToSummary(offering), exam.Instructions, exam.DurationMinutes, sections, targets,
            exam.CurrentScheme?.ToResponse(), log, can);
    }

    public static SchemeResponse ToResponse(this MarkingScheme scheme)
    {
        return new SchemeResponse(scheme.Version, scheme.Status.ToString(), scheme.Reason, scheme.AuthoredBy, scheme.AuthoredAt,
            scheme.Answers.Select(answer => new SchemeAnswerResponse(answer.QuestionId, answer.PartId, answer.Kind.ToString(),
                Split(answer.CorrectOptions, ','), answer.AllowPartialCredit, Split(answer.AcceptedAnswers, '\n'), answer.CaseSensitive,
                answer.NumericValue, answer.Tolerance, answer.Unit, answer.ModelAnswer)).ToList(),
            scheme.Criteria.OrderBy(item => item.Order).Select(item => new RubricCriterionResponse(item.QuestionId, item.PartId, item.Order,
                item.Description, item.MaxMarks, item.LevelDescriptors)).ToList());
    }

    public static QuestionDraft ToDraft(this QuestionRequest request)
    {
        return new QuestionDraft(request.Number, request.Order,
            AssessmentOutcome.ParseEnum<QuestionType>(request.Type, "Choose a supported question type."),
            request.Stem, request.MaxMarks, request.Options, request.Parts.Select(ToDraft).ToList());
    }

    public static SchemeDraft ToDraft(this SchemeRequest request)
    {
        return new SchemeDraft(
            request.Answers.Select(answer => new AnswerDraft(answer.QuestionId, answer.PartId, answer.CorrectOptions, answer.AllowPartialCredit,
                answer.AcceptedAnswers, answer.CaseSensitive, answer.NumericValue, answer.Tolerance, answer.Unit, answer.ModelAnswer)).ToList(),
            request.Criteria.Select(item => new CriterionDraft(item.QuestionId, item.PartId, item.Description, item.MaxMarks, item.LevelDescriptors))
                .ToList());
    }

    private static PartDraft ToDraft(PartRequest request)
    {
        return new PartDraft(request.Label, request.Stem, request.MaxMarks,
            AssessmentOutcome.ParseEnum<QuestionType>(request.Type, "Choose a supported part type."), request.Options,
            request.Children.Select(ToDraft).ToList());
    }

    private static QuestionResponse ToResponse(Question question)
    {
        return new QuestionResponse(question.Id, question.Number, question.Order, question.Type.ToString(), question.Stem, question.MaxMarks,
            question.OrderedOptions.Select(option => new OptionResponse(option.Label, option.Text)).ToList(),
            question.TopLevelParts.Select(part => ToResponse(question, part)).ToList());
    }

    private static PartResponse ToResponse(Question question, QuestionPart part)
    {
        return new PartResponse(part.Id, part.Label, part.Stem, part.MaxMarks, part.Type.ToString(),
            part.OrderedOptions.Select(option => new OptionResponse(option.Label, option.Text)).ToList(),
            question.ChildrenOf(part.Id).Select(child => ToResponse(question, child)).ToList());
    }

    private static List<string> Split(string? value, char separator)
    {
        return string.IsNullOrEmpty(value) ? [] : value.Split(separator).ToList();
    }
}
