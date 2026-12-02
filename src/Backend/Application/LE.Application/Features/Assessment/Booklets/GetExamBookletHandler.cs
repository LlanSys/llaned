using System.Globalization;
using System.Text;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Contracts;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Assessment.Booklets;

internal sealed class GetExamBookletHandler(
    IAssessmentUnitOfWork unit,
    ISender sender,
    IExamBookletRenderer renderer,
    IBookletQrSigner signer,
    ICurrentTenantProvider tenant)
    : IRequestHandler<GetExamBookletQuery, AppResponse<BookletFile>>,
        IRequestHandler<GetBookletForStudentQuery, AppResponse<BookletFile>>
{
    public async Task<AppResponse<BookletFile>> Handle(GetExamBookletQuery request, CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(request.ExamId, cancellationToken).ConfigureAwait(false);

        if (exam is null)
        {
            return AppResponses.NotFound<BookletFile>("Exam not found.");
        }

        var offering = await OfferingAccessReader.ReadAsync(sender, exam.CourseOfferingId, request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        if (!ExamAccessRules.Allows(request.Actor, offering, ExamCapability.View))
        {
            return AppResponses.NotFound<BookletFile>("Exam not found.");
        }

        if (!ExamAccessRules.Allows(request.Actor, offering, ExamCapability.Booklets) || offering is null)
        {
            return AssessmentOutcome.Forbidden<BookletFile>("Only the offering's lecturers or an exams officer can download booklets.");
        }

        if (exam.Status is not (ExamStatus.Approved or ExamStatus.Published))
        {
            return AppResponses.Failure<BookletFile>("Booklets are available once the exam is approved.");
        }

        if (!signer.IsConfigured)
        {
            return AppResponses.Failure<BookletFile>(AppError.DependencyUnavailable("Booklet signing is not configured. Ask an administrator to set the booklet QR signing key."));
        }

        var roster = await sender.Send(new GetOfferingRosterQuery(exam.CourseOfferingId), cancellationToken).ConfigureAwait(false);
        var students = (roster.Data ?? []).Where(item => request.StudentId is null || item.StudentId == request.StudentId)
            .Select(item => new BookletStudent(item.StudentId, item.RegistrationNumber, item.FullName)).ToList();

        if (students.Count == 0)
        {
            return AppResponses.Failure<BookletFile>(request.StudentId is null
                ? "The offering has no active students."
                : "This student is not on the offering's active roster.");
        }

        return AppResponses.Success(Render(exam, offering, students));
    }

    public async Task<AppResponse<BookletFile>> Handle(GetBookletForStudentQuery request, CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(request.ExamId, cancellationToken).ConfigureAwait(false);

        if (exam is null || exam.Status != ExamStatus.Published)
        {
            return AppResponses.NotFound<BookletFile>("Exam not found.");
        }

        if (!signer.IsConfigured)
        {
            return AppResponses.Failure<BookletFile>(AppError.DependencyUnavailable("Booklets cannot be printed right now. Ask your lecturer."));
        }

        var offering = await OfferingAccessReader.ReadAsync(sender, exam.CourseOfferingId, string.Empty, cancellationToken).ConfigureAwait(false);
        var roster = await sender.Send(new GetOfferingRosterQuery(exam.CourseOfferingId), cancellationToken).ConfigureAwait(false);
        var students = (roster.Data ?? []).Where(item => item.StudentId == request.StudentId)
            .Select(item => new BookletStudent(item.StudentId, item.RegistrationNumber, item.FullName)).Take(1).ToList();

        if (offering is null || students.Count == 0)
        {
            return AppResponses.NotFound<BookletFile>("Exam not found.");
        }

        return AppResponses.Success(Render(exam, offering, students));
    }

    private BookletFile Render(Exam exam, OfferingAccessResponse offering, List<BookletStudent> students)
    {
        var sections = exam.OrderedSections.Select(section => new BookletSection(section.Title, section.Instructions, section.RequiredAnswers,
            section.Questions.Count, section.OrderedQuestions.Select(question => Map(question)).ToList())).ToList();

        var document = new BookletDocument(exam.Id, Math.Max(exam.CurrentSchemeVersion, 1), TenantShort(tenant.TenantId), offering.CourseCode,
            offering.CourseTitle, offering.TermName, offering.GroupCode, exam.Title, exam.Kind.ToString(), exam.DurationMinutes,
            exam.ScheduledOn?.ToString("dd MMM yyyy", CultureInfo.GetCultureInfo("en-GB")), exam.Instructions, exam.TotalMarks, sections, students);

        var content = renderer.Render(document);
        var name = students.Count == 1 ? $"{offering.CourseCode}-{students[0].RegistrationNumber}" : $"{offering.CourseCode}-{exam.Title}-booklets";
        return new BookletFile(content, SafeFileName(name) + ".pdf", students.Count);
    }

    internal static string TenantShort(Guid tenantId)
    {
        return tenantId.ToString("N")[..8];
    }

    private static BookletQuestion Map(Question question)
    {
        if (question.Type == QuestionType.Structured)
        {
            return new BookletQuestion(question.Number, question.Stem, question.MaxMarks, question.Type.ToString(), [], 0,
                question.TopLevelParts.Select(part => Map(question, part)).ToList());
        }

        return new BookletQuestion(question.Number, question.Stem, question.MaxMarks, question.Type.ToString(),
            question.OrderedOptions.Select(option => $"{option.Label}. {option.Text}").ToList(), AnswerLines(question.Type, question.MaxMarks), []);
    }

    private static BookletQuestion Map(Question question, QuestionPart part)
    {
        var children = question.ChildrenOf(part.Id).Select(child => Map(question, child)).ToList();
        return new BookletQuestion($"({part.Label})", part.Stem, part.MaxMarks, part.Type.ToString(),
            part.OrderedOptions.Select(option => $"{option.Label}. {option.Text}").ToList(),
            children.Count > 0 ? 0 : AnswerLines(part.Type, part.MaxMarks), children);
    }

    /// <summary>
    /// Answer space by type and marks: choices are ticked; numeric answers get two lines; short answers get a line
    /// per mark (two to eight); longer written answers get roughly two lines per mark.
    /// </summary>
    internal static int AnswerLines(QuestionType type, decimal marks)
    {
        return type switch
        {
            QuestionType.Mcq or QuestionType.MultiSelect or QuestionType.TrueFalse => 0,
            QuestionType.Numeric => 2,
            QuestionType.ShortText => (int)Math.Clamp(Math.Ceiling(marks), 2, 8),
            _ => (int)Math.Clamp(Math.Ceiling(marks * 2), 4, 40)
        };
    }

    private static string SafeFileName(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            builder.Append(char.IsAsciiLetterOrDigit(character) ? character : '-');
        }

        return builder.ToString().Trim('-');
    }
}
