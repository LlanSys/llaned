using LE.Domain.Features.Assessment.Contracts;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Intake;

/// <summary>Serves Intake's named reads. Anchors follow the booklet renderer's order: sections, questions, then parts.</summary>
internal sealed class IntakeExamReadHandler(IAssessmentUnitOfWork unit)
    : IRequestHandler<GetPublishedExamForIntakeQuery, AppResponse<PublishedExamResponse>>,
        IRequestHandler<GetPublishedExamsForIntakeQuery, AppResponse<IReadOnlyList<PublishedExamResponse>>>
{
    public async Task<AppResponse<PublishedExamResponse>> Handle(GetPublishedExamForIntakeQuery request, CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(request.ExamId, cancellationToken).ConfigureAwait(false);

        if (exam is null)
        {
            return AppResponses.NotFound<PublishedExamResponse>("Exam not found.");
        }

        var anchors = new List<ExamAnchorResponse>();

        foreach (var section in exam.OrderedSections)
        {
            // Section titles carry no label. They only end the previous answer.
            anchors.Add(new ExamAnchorResponse(Guid.Empty, null, string.Empty, string.Empty, section.Title, "Section", false, 0, []));

            foreach (var question in section.OrderedQuestions)
            {
                AddQuestion(anchors, question);
            }
        }

        return AppResponses.Success(Map(exam, anchors));
    }

    public async Task<AppResponse<IReadOnlyList<PublishedExamResponse>>> Handle(
        GetPublishedExamsForIntakeQuery request,
        CancellationToken cancellationToken)
    {
        var offeringIds = request.OfferingIds?.Distinct().ToList();
        var examIds = request.ExamIds?.Distinct().ToList();
        var exams = await unit.Exams.ListAsync(query =>
        {
            var filtered = examIds is null
                ? query.Where(item => item.Status == ExamStatus.Published)
                : query.Where(item => examIds.Contains(item.Id));

            if (offeringIds is not null)
            {
                filtered = filtered.Where(item => offeringIds.Contains(item.CourseOfferingId));
            }

            return filtered.OrderByDescending(item => item.CreatedAt).Take(500);
        }, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<PublishedExamResponse> result = exams.Select(exam => Map(exam, [])).ToList();
        return AppResponses.Success(result);
    }

    private static PublishedExamResponse Map(Exam exam, IReadOnlyList<ExamAnchorResponse> anchors)
    {
        return new PublishedExamResponse(exam.Id, exam.CourseOfferingId, exam.TermId, exam.Title, exam.Kind.ToString(),
            exam.Status.ToString(), exam.CurrentSchemeVersion, exam.ScheduledOn, anchors);
    }

    private static void AddQuestion(List<ExamAnchorResponse> anchors, Question question)
    {
        var structured = question.Type == QuestionType.Structured;
        anchors.Add(new ExamAnchorResponse(question.Id, null, question.Number, question.Number, question.Stem, question.Type.ToString(),
            !structured, 0, structured ? [] : question.OrderedOptions.Select(option => option.Label).ToList()));

        if (!structured)
        {
            return;
        }

        foreach (var part in question.TopLevelParts)
        {
            AddPart(anchors, question, part, question.Number, 1);
        }
    }

    private static void AddPart(List<ExamAnchorResponse> anchors, Question question, QuestionPart part, string prefix, int depth)
    {
        var label = $"{prefix}({part.Label})";
        var children = question.ChildrenOf(part.Id).ToList();
        anchors.Add(new ExamAnchorResponse(question.Id, part.Id, $"({part.Label})", label, part.Stem, part.Type.ToString(),
            children.Count == 0, depth, part.OrderedOptions.Select(option => option.Label).ToList()));

        foreach (var child in children)
        {
            AddPart(anchors, question, child, label, depth + 1);
        }
    }
}
