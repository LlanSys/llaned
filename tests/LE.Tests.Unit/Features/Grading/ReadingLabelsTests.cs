using LE.Application.Features.Grading.Scoring;

namespace LE.Tests.Unit.Features.Grading;

public sealed class ReadingLabelsTests
{
    [Theory]
    [InlineData("2")]
    [InlineData(" 2 ")]
    [InlineData("[2]")]
    [InlineData("[ 2 ]")]
    [InlineData("[2] type Essay, 8 mark(s)")]
    [InlineData("  [2]: Essay")]
    [InlineData("[2]\nType: Essay, 8 mark(s)")]
    public void ExactAndBracketedLabelsMatchTheirTarget(string returned)
    {
        Assert.Equal([null, returned, null], Match(["1", "2", "12"], returned));
    }

    [Theory]
    [InlineData("[10] type Essay, 8 mark(s)")]
    [InlineData("[1(a)] type Essay, 8 mark(s)")]
    [InlineData("[1](a)")]
    [InlineData("[1] (a) type Essay")]
    [InlineData("[1][a]")]
    [InlineData("[1]0")]
    [InlineData("[1].2")]
    [InlineData("[1")]
    [InlineData("1 type Essay")]
    [InlineData("Question [1]")]
    [InlineData("[]")]
    public void SimilarOrUnclearLabelsNeverMatchQuestionOne(string returned)
    {
        Assert.Equal([null], Match(["1"], returned));
    }

    [Fact]
    public void SimilarLabelsEachTakeTheirOwnReading()
    {
        string[] targets = ["1(a)", "1(b)", "1(b)(i)", "10", "1"];
        string[] returned = ["[10] type Mcq", "[1] type Mcq", "[1(b)(i)] type Mcq", "[1(A)] type Mcq", "[1 (b)] type Mcq"];

        Assert.Equal(["[1(A)] type Mcq", "[1 (b)] type Mcq", "[1(b)(i)] type Mcq", "[10] type Mcq", "[1] type Mcq"], Match(targets, returned));
    }

    [Fact]
    public void TheExactLabelWinsAndAReadingServesOneTargetOnly()
    {
        Assert.Equal(["1"], Match(["1"], "[1] type Mcq", "1"));
        Assert.Equal(["[1]", null], Match(["[1]", "1"], "[1]"));
    }

    private static IEnumerable<string?> Match(string[] labels, params string[] returned)
    {
        var targets = labels.Select(label => new GradingTarget(Guid.CreateVersion7(), null, label, GradingTargetKind.ShortText, 1m, "Stem", [], null, []))
            .ToList();

        var readings = returned.Select(label => new ModelAnswerReading(label, "x", [], false, [1], false, 1m, [])).ToList();
        return ReadingLabels.Match(targets, readings).Select(reading => reading?.Label);
    }
}
