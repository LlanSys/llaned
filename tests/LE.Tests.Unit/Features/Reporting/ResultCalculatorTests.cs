using LE.Domain.Features.Reporting.Results;

namespace LE.Tests.Unit.Features.Reporting;

public sealed class ResultCalculatorTests
{
    private static readonly ResultExam Cat1 = new(Guid.CreateVersion7(), "CAT 1", ResultExamKind.Cat);
    private static readonly ResultExam Cat2 = new(Guid.CreateVersion7(), "CAT 2", ResultExamKind.Cat);
    private static readonly ResultExam Main = new(Guid.CreateVersion7(), "Main Exam", ResultExamKind.MainExam);
    private static readonly ResultExam Supplementary = new(Guid.CreateVersion7(), "Supplementary", ResultExamKind.Supplementary);
    private static readonly GradingScale Degree = GradingScale.StartingFor("Degree");

    [Fact]
    public void CatsAreAveragedAsPercentagesAndOnlyTheTotalIsRounded()
    {
        // CATs 50% and 100% average 75%: 22.5. Exam 60%: 42. Together 64.5.
        var result = Calculate([Cat1, Cat2, Main], [Mark(Cat1, 10, 20), Mark(Cat2, 30, 30), Mark(Main, 42, 70)]);
        Assert.Equal((22.5m, 42m, 65, "B", ResultStatus.Pass), (result.Cat, result.Exam, result.Total, result.Grade, result.Status));
    }

    [Theory]
    [InlineData(69.49, 69, "B")]
    [InlineData(69.5, 70, "A")]
    [InlineData(39.49, 39, "E")]
    [InlineData(39.5, 40, "D")]
    [InlineData(0, 0, "E")]
    [InlineData(100, 100, "A")]
    public void GradeBoundariesUseTheRoundedTotal(double percent, int total, string grade)
    {
        var result = Calculate([Main], [Mark(Main, (decimal)percent, 100)], catPercent: 0);
        Assert.Equal((total, grade), (result.Total, result.Grade));
    }

    [Fact]
    public void RepeatingDecimalsDoNotDropAnExactHalf()
    {
        // CAT 1/3 of 30 is 10; exam 59.5/70 of 70 is 59.5: exactly 69.5.
        var result = Calculate([Cat1, Main], [Mark(Cat1, 1, 3), Mark(Main, 59.5m, 70)]);
        Assert.Equal((70, "A"), (result.Total, result.Grade));
    }

    [Fact]
    public void AMissingMarkIsNeverZero()
    {
        var noCat = Calculate([Cat1, Cat2, Main], [Mark(Cat1, 20, 20), Mark(Main, 70, 70)]);
        Assert.Equal((null, null, ResultStatus.Missing, "Missing: CAT 2"), (noCat.Total, noCat.Grade, noCat.Status, noCat.Note));
        Assert.Null(noCat.Cat);
        Assert.Equal(70m, noCat.Exam);

        Assert.Equal("Missing: CAT 1, Main Exam", Calculate([Cat1, Main], []).Note);
        Assert.Equal("Missing: CAT, Main exam", Calculate([], []).Note);
        Assert.Equal(ResultStatus.Missing, Calculate([Cat1, Main], [Mark(Cat1, 0, 0), Mark(Main, 1, 1)]).Status);
    }

    [Fact]
    public void AScoreOfZeroIsARealMark()
    {
        var result = Calculate([Cat1, Main], [Mark(Cat1, 0, 20), Mark(Main, 0, 70)]);
        Assert.Equal((0, "E", ResultStatus.Fail), (result.Total, result.Grade, result.Status));
    }

    [Fact]
    public void ExamsWithNoWeightDoNotHoldUpTheResult()
    {
        Assert.Equal(60, Calculate([Cat1, Main], [Mark(Main, 60, 100)], catPercent: 0).Total);
        Assert.Equal(60, Calculate([Cat1, Main], [Mark(Cat1, 60, 100)], catPercent: 100).Total);
    }

    [Theory]
    [InlineData(90, 40, "D", ResultStatus.Pass)]
    [InlineData(39.5, 40, "D", ResultStatus.Pass)]
    [InlineData(35, 35, "E", ResultStatus.Fail)]
    public void ASupplementaryReplacesAFailedTotalUpToThePassMark(double percent, int total, string grade, ResultStatus status)
    {
        var result = Calculate([Cat1, Main, Supplementary], [Mark(Cat1, 5, 20), Mark(Main, 20, 70), Mark(Supplementary, (decimal)percent, 100)]);
        Assert.Equal((total, grade, status, "Supplementary"), (result.Total, result.Grade, result.Status, result.Note));
    }

    [Fact]
    public void ASupplementaryDoesNotChangeAPassOrFillInAMissingExam()
    {
        Assert.Equal(90, Calculate([Cat1, Main, Supplementary], [Mark(Cat1, 18, 20), Mark(Main, 63, 70), Mark(Supplementary, 10, 100)]).Total);
        Assert.Equal(ResultStatus.Missing, Calculate([Cat1, Main, Supplementary], [Mark(Cat1, 18, 20), Mark(Supplementary, 90, 100)]).Status);
    }

    [Fact]
    public void ContradictoryMarksGiveNoResult()
    {
        var repeated = Calculate([Cat1, Main], [Mark(Cat1, 5, 20), Mark(Cat1, 10, 20), Mark(Main, 50, 70)]);
        Assert.Equal((null, null, ResultStatus.Unclear, "More than one mark for CAT 1"), (repeated.Total, repeated.Grade, repeated.Status, repeated.Note));

        var second = new ResultExam(Guid.CreateVersion7(), "Main Exam B", ResultExamKind.MainExam);
        Assert.Equal(ResultStatus.Unclear, Calculate([Cat1, Main, second], [Mark(Cat1, 5, 20), Mark(Main, 50, 70)]).Status);
    }

    [Fact]
    public void MarksFromExamsThatDoNotCountAreIgnored()
    {
        var practice = new ResultExam(Guid.CreateVersion7(), "Practice", ResultExamKind.Cat);
        var result = Calculate([Cat1, Main], [Mark(Cat1, 20, 20), Mark(Main, 70, 70), Mark(practice, 0, 20), Mark(practice, 1, 20)]);
        Assert.Equal(100, result.Total);
    }

    [Theory]
    [InlineData("Postgraduate", 49, "E", ResultStatus.Fail)]
    [InlineData("Postgraduate", 50, "C", ResultStatus.Pass)]
    [InlineData("Diploma", 80, "Distinction", ResultStatus.Pass)]
    [InlineData("Diploma", 79, "Credit", ResultStatus.Pass)]
    [InlineData("Certificate", 40, "Pass", ResultStatus.Pass)]
    [InlineData("Certificate", 39, "Fail", ResultStatus.Fail)]
    [InlineData(null, 40, "D", ResultStatus.Pass)]
    public void EachLevelHasItsOwnStartingScale(string? level, int mark, string grade, ResultStatus status)
    {
        var result = ResultCalculator.Calculate([Main], [Mark(Main, mark, 100)], 0, GradingScale.StartingFor(level));
        Assert.Equal((grade, status), (result.Grade, result.Status));
    }

    private static CourseResult Calculate(IReadOnlyCollection<ResultExam> exams, IReadOnlyCollection<ResultMark> marks, int catPercent = 30)
    {
        return ResultCalculator.Calculate(exams, marks, catPercent, Degree);
    }

    private static ResultMark Mark(ResultExam exam, decimal marks, decimal max)
    {
        return new ResultMark(exam.ExamId, marks, max);
    }
}
