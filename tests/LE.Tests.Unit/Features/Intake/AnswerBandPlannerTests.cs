using LE.Application.Features.Intake.Extraction;

namespace LE.Tests.Unit.Features.Intake;

public sealed class AnswerBandPlannerTests
{
    [Fact]
    public void StripsBetweenConfidentPrintedLinesBecomeAnswerBands()
    {
        PrintedLineBox[] lines =
        [
            new("CSC 301 · CAT 1", 0.97m, 40, 70),
            new("Section A", 0.95m, 120, 150),
            new("1 Define a stable sorting algorithm. [5]", 0.93m, 160, 190),
            new("Page 2 of 2", 0.96m, 1500, 1530)
        ];

        var bands = AnswerBandPlanner.Plan(lines, 1600);

        Assert.Equal([new AnswerBand(0, 40), new AnswerBand(70, 120), new AnswerBand(190, 1500), new AnswerBand(1530, 1600)], bands);
    }

    [Fact]
    public void LowConfidencePrintedLinesAreTreatedAsHandwritingSpace()
    {
        PrintedLineBox[] lines =
        [
            new("1 Define a stable sorting algorithm. [5]", 0.93m, 100, 130),
            new("lt keeps eqval keys in order", 0.31m, 180, 220),
            new("Page 2 of 2", 0.96m, 900, 930)
        ];

        var bands = AnswerBandPlanner.Plan(lines, 1000);

        Assert.Contains(new AnswerBand(130, 900), bands);
        Assert.Equal(["1 Define a stable sorting algorithm. [5]", "Page 2 of 2"], AnswerBandPlanner.Printed(lines).Select(line => line.Text));
    }

    [Fact]
    public void NarrowGapsAndOverlappingLinesDoNotCreateBands()
    {
        PrintedLineBox[] lines =
        [
            new("2 Answer both parts about stacks. [6]", 0.9m, 10, 40),
            new("(a) Define a stack. [3]", 0.9m, 35, 60),
            new("(b) Give one use. [3]", 0.9m, 70, 95)
        ];

        var bands = AnswerBandPlanner.Plan(lines, 120);

        Assert.Equal([new AnswerBand(95, 120)], bands);
    }

    [Fact]
    public void MergeKeepsPrintedTextAndOnlyTheHandwritingInsideBands()
    {
        PrintedLineBox[] printed =
        [
            new("Section A", 0.95m, 100, 130),
            new("1 Define a stable sorting algorithm. [5]", 0.93m, 140, 170),
            new("Page 1 of 2", 0.96m, 900, 930)
        ];
        HandwrittenLineBox[] written =
        [
            new("1 Detine a stab1e sortinq", 0.4m, 140, 170, 20),
            new("original order.", 0.68m, 260, 290, 40),
            new("It keeps equal keys in their", 0.71m, 210, 240, 40),
            new("", 0.9m, 400, 420, 40)
        ];

        var merged = AnswerBandPlanner.Merge(printed, written, AnswerBandPlanner.Plan(printed, 1000));

        Assert.Equal(
            ["Section A", "1 Define a stable sorting algorithm. [5]", "It keeps equal keys in their", "original order.", "Page 1 of 2"],
            merged.Select(line => line.Text));
    }

    [Fact]
    public void APageWithNoPrintedTextIsOneBand()
    {
        Assert.Equal([new AnswerBand(0, 800)], AnswerBandPlanner.Plan([], 800));
    }

    [Fact]
    public void HandwritingReadInABandIsAssignedToTheLabelAboveIt()
    {
        var anchors = new LE.SharedKernel.Features.Assessment.Exams.Dtos.ExamAnchorResponse[]
        {
            new(Guid.CreateVersion7(), null, "1", "1", "Define a stable sorting algorithm.", "ShortText", true, 5, [])
        };

        // Printed lines first, then the band's handwriting, ordered top to bottom as the IronOCR adapter merges them.
        var lines = new LE.Application.Features.Intake.Contracts.ExtractedLine[]
        {
            new(1, "Section A", 0.95m),
            new(1, "1 Define a stable sorting algorithm. [5]", 0.93m),
            new(1, "It keeps equal keys in their", 0.71m),
            new(1, "original order.", 0.68m)
        };

        var answer = Assert.Single(AnswerSegmenter.Segment(lines, anchors));

        Assert.Equal("It keeps equal keys in their original order.", answer.Text);
        Assert.Equal(0.68m, answer.Confidence);
    }
}
