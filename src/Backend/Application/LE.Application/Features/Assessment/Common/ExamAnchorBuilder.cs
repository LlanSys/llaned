using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;

namespace LE.Application.Features.Assessment.Common;

/// <summary>An exam's printed anchors in the booklet renderer's order: sections, questions, then parts.</summary>
internal static class ExamAnchorBuilder
{
    public static List<ExamAnchorResponse> Build(Exam exam)
    {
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

        return anchors;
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
