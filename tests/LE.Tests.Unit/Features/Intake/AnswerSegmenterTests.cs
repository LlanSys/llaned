using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;

namespace LE.Tests.Unit.Features.Intake;

public sealed class AnswerSegmenterTests
{
    private static readonly Guid Mcq = Guid.CreateVersion7();
    private static readonly Guid Structured = Guid.CreateVersion7();
    private static readonly Guid PartA = Guid.CreateVersion7();
    private static readonly Guid PartB = Guid.CreateVersion7();
    private static readonly Guid Essay = Guid.CreateVersion7();

    private static readonly IReadOnlyList<ExamAnchorResponse> Anchors =
    [
        new(Guid.Empty, null, "", "", "Section A", "Section", false, 0, []),
        new(Mcq, null, "1", "1", "Which structure is LIFO?", "Mcq", true, 0, ["A", "B", "C"]),
        new(Structured, null, "2", "2", "Answer both parts about stacks.", "Structured", false, 0, []),
        new(Structured, PartA, "(a)", "2(a)", "Define a stack.", "ShortText", true, 1, []),
        new(Structured, PartB, "(b)", "2(b)", "Give one use of a stack.", "ShortText", true, 1, []),
        new(Guid.Empty, null, "", "", "Section B", "Section", false, 0, []),
        new(Essay, null, "3", "3", "Compare stacks and queues in detail.", "Essay", true, 0, [])
    ];

    [Fact]
    public void AnswersAreAssignedBetweenPrintedLabels()
    {
        var lines = Lines(
            (1, "CSC 301 · CAT 1", 1m),
            (1, "CSC/1 · Jane Wanjiru", 1m),
            (1, "Instructions: answer all questions.", 1m),
            (1, "Page 1 of 2", 1m),
            (2, "CSC 301 · CAT 1", 1m),
            (2, "CSC/1 · Jane Wanjiru", 1m),
            (2, "Section A", 1m),
            (2, "1 Which structure is LIFO? [2]", 0.99m),
            (2, "[ ] A. Queue", 0.9m),
            (2, "[x] B. Stack", 0.8m),
            (2, "2 Answer both parts about stacks. [6]", 0.99m),
            (2, "(a) Define a stack. [3]", 0.98m),
            (2, "A last in first out list", 0.7m),
            (2, "(b) Give one use of a stack. [3]", 0.97m),
            (2, "Undo history", 0.5m),
            (2, "Section B", 1m),
            (2, "3 Compare stacks and queues", 0.96m),
            (2, "in detail. [10]", 0.96m),
            (2, "Stacks pop the newest item;", 0.88m),
            (2, "queues the oldest.", 0.86m),
            (2, "Page 2 of 2", 1m));

        var answers = AnswerSegmenter.Segment(lines, Anchors);

        Assert.Equal(["1", "2(a)", "2(b)", "3"], answers.Select(answer => answer.Label));
        Assert.Equal("B", answers[0].Text);
        Assert.Equal("A last in first out list", answers[1].Text);
        Assert.Equal(0.7m, answers[1].Confidence);
        Assert.Equal("Undo history", answers[2].Text);
        Assert.Equal(0.5m, answers[2].Confidence);
        Assert.Equal("Stacks pop the newest item; queues the oldest.", answers[3].Text);
        Assert.Equal(0.86m, answers[3].Confidence);
        Assert.Equal("2", answers[3].PageRefs);
    }

    [Fact]
    public void MissingLabelsGiveEmptyAnswersWithZeroConfidence()
    {
        var answers = AnswerSegmenter.Segment(Lines((1, "Some handwriting with no labels", 0.9m)), Anchors);

        Assert.Equal(4, answers.Count);
        Assert.All(answers, answer =>
        {
            Assert.Equal(string.Empty, answer.Text);
            Assert.Equal(0m, answer.Confidence);
        });
    }

    [Fact]
    public void BlankAnswersKeepTheirAnchorConfidence()
    {
        var answers = AnswerSegmenter.Segment(Lines((1, "3 Compare stacks and queues in detail. [10]", 0.9m)),
            [new(Essay, null, "3", "3", "Compare stacks and queues in detail.", "Essay", true, 0, [])]);

        var answer = Assert.Single(answers);
        Assert.Equal(string.Empty, answer.Text);
        Assert.Equal(0.9m, answer.Confidence);
    }

    private static List<ExtractedLine> Lines(params (int Page, string Text, decimal Confidence)[] lines)
    {
        return lines.Select(line => new ExtractedLine(line.Page, line.Text, line.Confidence)).ToList();
    }
}
