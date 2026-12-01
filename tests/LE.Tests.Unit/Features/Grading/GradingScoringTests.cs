using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Scoring;
using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingScoringTests
{
    private static readonly IReadOnlyList<GradingTarget> Targets = GradingTargets.Build(GradingTestData.Scheme());

    [Theory]
    [InlineData("B", 2)]
    [InlineData("b", 2)]
    [InlineData("A", 0)]
    [InlineData("A, B", 0)]
    [InlineData("", 0)]
    public void SingleAnswerQuestionsNeedExactlyTheCorrectOption(string written, decimal expected)
    {
        Assert.Equal(expected, ObjectiveScorer.Score(Target("1"), [], written));
    }

    [Fact]
    public void MultiSelectGivesPartialCreditAndTakesItBackForWrongOptions()
    {
        var target = Target("2");
        Assert.Equal(3m, ObjectiveScorer.Score(target, ["A", "C", "D"], null));
        Assert.Equal(2m, ObjectiveScorer.Score(target, ["A", "C"], null));
        Assert.Equal(1m, ObjectiveScorer.Score(target, ["A", "C", "B"], null));
        Assert.Equal(0m, ObjectiveScorer.Score(target, ["B"], null));
        Assert.Equal(0m, ObjectiveScorer.Score(target, [], null));
    }

    [Fact]
    public void MultiSelectWithoutPartialCreditIsAllOrNothing()
    {
        var target = GradingTargets.Build(GradingTestData.Scheme(partialCredit: false)).Single(item => item.Label == "2");
        Assert.Equal(3m, ObjectiveScorer.Score(target, ["D", "C", "A"], null));
        Assert.Equal(0m, ObjectiveScorer.Score(target, ["A", "C"], null));
    }

    [Theory]
    [InlineData("True", 1)]
    [InlineData("t", 1)]
    [InlineData("TRUE.", 1)]
    [InlineData("False", 0)]
    [InlineData("maybe", 0)]
    public void TrueFalseAcceptsWordsOrLetters(string written, decimal expected)
    {
        Assert.Equal(expected, ObjectiveScorer.Score(Target("3"), [], written));
    }

    [Fact]
    public void ShortAnswersFollowTheSchemesCaseRule()
    {
        Assert.Equal(2m, ObjectiveScorer.Score(Target("4"), [], "  lifo. "));
        Assert.Equal(2m, ObjectiveScorer.Score(Target("4"), [], "Last   in, first out"));
        Assert.Equal(0m, ObjectiveScorer.Score(Target("4"), [], "FIFO"));

        var strict = GradingTargets.Build(GradingTestData.Scheme(caseSensitive: true)).Single(item => item.Label == "4");
        Assert.Equal(0m, ObjectiveScorer.Score(strict, [], "lifo"));
        Assert.Equal(2m, ObjectiveScorer.Score(strict, [], "LIFO"));
    }

    [Theory]
    [InlineData("12.5", 2)]
    [InlineData("12.58 m", 2)]
    [InlineData("12.4", 2)]
    [InlineData("12.7m", 0)]
    [InlineData("1,250", 0)]
    [InlineData("about twelve", 0)]
    public void NumericAnswersAreScoredWithinTheTolerance(string written, decimal expected)
    {
        Assert.Equal(expected, ObjectiveScorer.Score(Target("5"), [], written));
    }

    [Fact]
    public void AssembledGradesScoreObjectiveTargetsInCodeAndSumClampedCriteria()
    {
        var parsed = GradingResponseParser.Parse(GradingTestData.PerfectJson());
        var answers = GradeAssembler.Assemble(Targets, parsed.Answers!, GradingPolicy.Default);

        Assert.Equal(6, answers.Count);
        Assert.All(answers.Take(5), answer => Assert.Equal(GradingMethod.Deterministic, answer.Method));
        Assert.Equal([2m, 3m, 1m, 2m, 2m], answers.Take(5).Select(answer => answer.Score));
        Assert.Equal("A,C,D", answers[1].ChosenOptions);

        var essay = answers[5];
        Assert.Equal(GradingMethod.Model, essay.Method);
        Assert.Equal(9.5m, essay.Score);
        Assert.Equal([0, 1, 2], essay.Criteria.Select(item => item.Order));
        Assert.All(answers, answer => Assert.False(answer.NeedsReview));
    }

    [Fact]
    public void ScoresAboveACriterionMaximumAreClampedAndFlagged()
    {
        var json = GradingTestData.PerfectJson().Replace("\"criterion\":1,\"score\":4", "\"criterion\":1,\"score\":9", StringComparison.Ordinal);
        var essay = GradeAssembler.Assemble(Targets, GradingResponseParser.Parse(json).Answers!, GradingPolicy.Default)[5];

        Assert.Equal(4m, essay.Criteria[0].Score);
        Assert.Equal(9.5m, essay.Score);
        Assert.True(essay.NeedsReview);
        Assert.Contains("Criterion 1 was scored outside", essay.ReviewReason, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingTargetsAndCriteriaAreUnscoredAndFlagged()
    {
        var json = GradingTestData.PerfectJson()
            .Replace("{\"criterion\":3,\"score\":2,\"reason\":\"Yes.\"}", string.Empty, StringComparison.Ordinal)
            .Replace("\"reason\":\"Mostly.\"},]", "\"reason\":\"Mostly.\"}]", StringComparison.Ordinal);

        var readings = GradingResponseParser.Parse(json).Answers!.Where(answer => answer.Label != "4").ToList();
        var answers = GradeAssembler.Assemble(Targets, readings, GradingPolicy.Default);

        Assert.True(answers[3].NeedsReview);
        Assert.Equal(GradeAssembler.MissingReading, answers[3].ReviewReason);
        Assert.Equal(0m, answers[3].Score);
        Assert.True(answers[5].NeedsReview);
        Assert.Equal(7.5m, answers[5].Score);
        Assert.Contains("Criterion 3 was not scored.", answers[5].ReviewReason, StringComparison.Ordinal);
    }

    [Fact]
    public void ReviewRulesFlagLowConfidenceDiagramsAndUnreadableAnswers()
    {
        var reading = new ModelAnswerReading("1", "B", ["B"], false, [1], false, 0.95m, []);
        Assert.Null(ReviewRules.Evaluate(GradingPolicy.Default, reading));
        Assert.Contains("65% confidence", ReviewRules.Evaluate(GradingPolicy.Default, reading with
        {
            Confidence = 0.65m
        }), StringComparison.Ordinal);

        Assert.Contains("diagram", ReviewRules.Evaluate(GradingPolicy.Default, reading with
        {
            HasDiagram = true
        }), StringComparison.Ordinal);

        Assert.Null(ReviewRules.Evaluate(GradingPolicy.Default with
        {
            ReviewDiagrams = false
        }, reading with
        {
            HasDiagram = true
        }));

        Assert.Contains("unreadable", ReviewRules.Evaluate(GradingPolicy.Default, reading with
        {
            Unreadable = true
        }), StringComparison.Ordinal);

        var unreadable = GradeAssembler.Assemble([Target("1")], [reading with { Unreadable = true }], GradingPolicy.Default).Single();
        Assert.Equal(0m, unreadable.Score);
        Assert.True(unreadable.NeedsReview);
    }

    [Fact]
    public void TypedObjectiveScriptsAreScoredWithoutTheModelOnlyWhenEverythingIsReadable()
    {
        var objective = Targets.Where(target => !target.UsesRubric).ToList();
        var answers = new[]
        {
            GradingTestData.Transcribed(GradingTestData.Mcq, "B"),
            GradingTestData.Transcribed(GradingTestData.Multi, "A, C"),
            GradingTestData.Transcribed(GradingTestData.TrueFalse, "False"),
            GradingTestData.Transcribed(GradingTestData.Short, "LIFO"),
            GradingTestData.Transcribed(GradingTestData.Numeric, "12.5")
        };

        var typed = TypedScriptGrader.TryGrade(objective, GradingTestData.Script("PdfText", answers), GradingPolicy.Default);
        Assert.NotNull(typed);
        Assert.Equal([2m, 2m, 0m, 2m, 2m], typed!.Select(answer => answer.Score));

        Assert.Null(TypedScriptGrader.TryGrade(Targets, GradingTestData.Script("PdfText", answers), GradingPolicy.Default));
        Assert.Null(TypedScriptGrader.TryGrade(objective, GradingTestData.Script("IronOcr", answers), GradingPolicy.Default));
        Assert.Null(TypedScriptGrader.TryGrade(objective, GradingTestData.Script("PdfText", answers), GradingPolicy.Default with
        {
            SkipModelForTypedObjective = false
        }));

        Assert.Null(TypedScriptGrader.TryGrade(objective, GradingTestData.Script("PdfText", [.. answers.Skip(1), GradingTestData.Transcribed(GradingTestData.Mcq, "B", 0.9m)]),
            GradingPolicy.Default));
    }

    [Fact]
    public void TheCostGuardStopsBeforeEitherLimitIsPassed()
    {
        Assert.Null(GradingCostGuard.Check(10m, 50m, 5m, 25m, 100m));
        Assert.Null(GradingCostGuard.Check(20m, 50m, 5m, 25m, 100m));
        Assert.Contains("run cost limit of $25", GradingCostGuard.Check(20.01m, 50m, 5m, 25m, 100m), StringComparison.Ordinal);
        Assert.Contains("monthly grading budget of $100", GradingCostGuard.Check(1m, 96m, 5m, 25m, 100m), StringComparison.Ordinal);
        Assert.Null(GradingCostGuard.Check(1_000m, 1_000m, 5m, null, null));
        Assert.Equal(0.036m, new ModelPrice(4m, 20m).Cost(4_000, 1_000));
    }

    private static GradingTarget Target(string label)
    {
        return Targets.Single(target => target.Label == label);
    }
}
