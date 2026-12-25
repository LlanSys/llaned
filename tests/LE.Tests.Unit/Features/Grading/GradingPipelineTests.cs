using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Processing;
using LE.Application.Features.Grading.Scoring;
using LE.Application.Features.Intake.Grading;
using NSubstitute;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingPipelineTests
{
    private readonly IGradingModel _model = Substitute.For<IGradingModel>();
    private readonly IGradingPageSource _pages = Substitute.For<IGradingPageSource>();
    private readonly IGradingConfiguration _configuration = Substitute.For<IGradingConfiguration>();
    private readonly List<(decimal Spent, decimal Estimate)> _approvals = [];
    private bool _approve = true;

    public GradingPipelineTests()
    {
        _model.Provider.Returns("BedrockClaude");
        _model.Model.Returns("anthropic.claude-opus-5-5");
        _configuration.Policy.Returns(GradingPolicy.Default);
        _configuration.PriceForAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ModelPrice(4m, 20m));
        _configuration.EstimateTokens(Arg.Any<int>()).Returns((12_000L, 8_000L));
        _pages.LoadAsync(Arg.Any<ScriptForGrading>(), Arg.Any<CancellationToken>())
            .Returns([new GradingPageImage(1, new byte[] { 1 }, 10, 14), new GradingPageImage(2, new byte[] { 2 }, 10, 14)]);
    }

    [Fact]
    public async Task OneCallGradesEveryTargetAndRecordsTheAudit()
    {
        Respond(Result(GradingModelOutcome.Completed, GradingTestData.PerfectJson()));

        var outcome = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None);

        Assert.Null(outcome.ReviewReason);
        Assert.Equal(20m, outcome.MaxMarks);
        Assert.Equal(19.5m, outcome.Answers.Sum(answer => answer.Score));
        Assert.Equal("BedrockClaude", outcome.Audit.Provider);
        Assert.Equal("req-1", outcome.Audit.RequestId);
        Assert.Equal(1_000, outcome.Audit.InputTokens);
        Assert.Equal(0.014m, outcome.Audit.EstimatedCostUsd);
        Assert.Equal(GradingTestData.PerfectJson(), ScriptGradingPipeline.Decompress(outcome.Audit.RawResponse));
        await _model.Received(1).GradeAsync(Arg.Is<GradingModelRequest>(request => request.Pages.Count == 2 && request.Targets.Count == 6),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidOutputIsRetriedOnceThenLeftForReview()
    {
        Respond(Result(GradingModelOutcome.Completed, "not json"), Result(GradingModelOutcome.Completed, GradingTestData.PerfectJson()));
        var recovered = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None);
        Assert.Null(recovered.ReviewReason);
        Assert.Equal(2_000, recovered.Audit.InputTokens);

        _model.ClearReceivedCalls();
        Respond(Result(GradingModelOutcome.Completed, "not json"), Result(GradingModelOutcome.Completed, "{\"answers\":5}"));
        var failed = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None);

        Assert.Contains("retried once", failed.ReviewReason, StringComparison.Ordinal);
        Assert.All(failed.Answers, answer => Assert.True(answer.NeedsReview && answer.Score == 0m));
        await _model.Received(2).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ARefusalLeavesTheScriptForReviewWithoutRetrying()
    {
        Respond(Result(GradingModelOutcome.Refused, null, "cyber"));

        var outcome = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None);

        Assert.Equal("The model declined to grade this script (cyber).", outcome.ReviewReason);
        Assert.All(outcome.Answers, answer => Assert.True(answer.NeedsReview));
        await _model.Received(1).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProviderFailuresSurfaceToTheWorker()
    {
        _model.GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>())
            .Returns<GradingModelResult>(_ => throw new GradingModelException(GradingFailureKind.Access, "Denied."));

        var exception = await Assert.ThrowsAsync<GradingModelException>(() =>
            Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None));

        Assert.Equal(GradingFailureKind.Access, exception.Kind);
    }

    [Fact]
    public async Task TypedObjectiveScriptsNeverCallTheModel()
    {
        var scheme = GradingTestData.Scheme();
        var objective = scheme with
        {
            Targets = scheme.Targets.Where(target => target.Type != "Essay").ToList()
        };

        var answers = new[] { GradingTestData.Mcq, GradingTestData.Multi, GradingTestData.TrueFalse, GradingTestData.Short, GradingTestData.Numeric }
            .Select(id => GradingTestData.Transcribed(id, id == GradingTestData.Mcq ? "B" : "x")).ToList();

        var outcome = await Pipeline().GradeAsync(objective, GradingTestData.Script("PdfText", answers), ApproveAsync, CancellationToken.None);

        Assert.Equal(ScriptGradingPipeline.DeterministicProvider, outcome.Audit.Provider);
        Assert.Equal(2m, outcome.Answers.Sum(answer => answer.Score));
        await _model.DidNotReceive().GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnAnswerTheModelLeftOutIsAskedForAloneAndRecovered()
    {
        Respond(Result(GradingModelOutcome.Completed, GradingTestData.JsonFor("1", "2", "4", "5", "6")),
            new GradingModelResult(GradingModelOutcome.Completed, GradingTestData.JsonFor("3"), "req-2", 900, 100, null));

        var outcome = await GradeAsync();

        Assert.Null(outcome.ReviewReason);
        Assert.Equal(["1", "2", "3", "4", "5", "6"], outcome.Answers.Select(answer => answer.Label));
        Assert.Equal(19.5m, outcome.Answers.Sum(answer => answer.Score));
        Assert.All(outcome.Answers, answer => Assert.False(answer.NeedsReview));

        // Both calls are paid for and kept in the audit: 1,900 input and 600 output tokens.
        Assert.Equal(1_900, outcome.Audit.InputTokens);
        Assert.Equal(600, outcome.Audit.OutputTokens);
        Assert.Equal(0.0196m, outcome.Audit.EstimatedCostUsd);
        Assert.Equal("req-1, req-2", outcome.Audit.RequestId);
        Assert.Equal(GradingTestData.JsonFor("1", "2", "4", "5", "6") + "\n" + GradingTestData.JsonFor("3"),
            ScriptGradingPipeline.Decompress(outcome.Audit.RawResponse));

        // The spend so far is the first call; the estimate is 12,000 input and 8,000 output tokens.
        Assert.Equal((0.014m, 0.208m), Assert.Single(_approvals));
        await _model.Received(1).GradeAsync(Arg.Is<GradingModelRequest>(request => request.Targets.Count == 1 && request.Targets[0].Label == "3"
            && request.Pages.Count == 2 && request.Prompt.Instructions.Contains(GradingPrompt.FollowUp, StringComparison.Ordinal)
            && !request.Prompt.Instructions.Contains("[4]", StringComparison.Ordinal)), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnAnswerStillLeftOutIsFlaggedAfterOneFollowUp()
    {
        Respond(Result(GradingModelOutcome.Completed, GradingTestData.JsonFor("1", "2", "4", "5", "6")),
            Result(GradingModelOutcome.Completed, GradingTestData.JsonFor("1")));

        var outcome = await GradeAsync();

        AssertOnlyQuestionThreeIsFlagged(outcome, ScriptGradingPipeline.FollowUpEmpty);
        Assert.Equal(2_000, outcome.Audit.InputTokens);
        await _model.Received(2).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ALeftOutAnswerIsNotAskedForAgainWhenTheCostLimitIsReached()
    {
        _approve = false;
        Respond(Result(GradingModelOutcome.Completed, GradingTestData.JsonFor("1", "2", "4", "5", "6")));

        var outcome = await GradeAsync();

        AssertOnlyQuestionThreeIsFlagged(outcome, ScriptGradingPipeline.FollowUpOverLimit);
        Assert.Equal(1_000, outcome.Audit.InputTokens);
        await _model.Received(1).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("refused")]
    [InlineData("truncated")]
    [InlineData("invalid")]
    [InlineData("unavailable")]
    [InlineData("timeout")]
    public async Task AFailedFollowUpKeepsTheReadingsAlreadyPaidFor(string failure)
    {
        var calls = 0;
        _model.GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>()).Returns(_ => ++calls == 1
            ? Result(GradingModelOutcome.Completed, GradingTestData.JsonFor("1", "2", "4", "5", "6"))
            : failure switch
            {
                "refused" => Result(GradingModelOutcome.Refused, null),
                "truncated" => Result(GradingModelOutcome.Truncated, GradingTestData.JsonFor("3")),
                "invalid" => Result(GradingModelOutcome.Completed, "not json"),
                "timeout" => throw new TaskCanceledException("The request timed out."),
                _ => throw new GradingModelException(GradingFailureKind.Transient, "Busy.")
            });

        var outcome = await GradeAsync();

        AssertOnlyQuestionThreeIsFlagged(outcome, ScriptGradingPipeline.FollowUpFailed);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task CopiedPromptHeadingsNeedNoFollowUp()
    {
        var json = GradingTestData.PerfectJson().Replace("\"label\":\"6\"", "\"label\":\"[6] type Essay, 10 mark(s)\"", StringComparison.Ordinal);
        Respond(Result(GradingModelOutcome.Completed, json));

        var outcome = await GradeAsync();

        Assert.Equal(19.5m, outcome.Answers.Sum(answer => answer.Score));
        Assert.Empty(_approvals);
        await _model.Received(1).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    private static void AssertOnlyQuestionThreeIsFlagged(ScriptGradingOutcome outcome, string reason)
    {
        var flagged = Assert.Single(outcome.Answers, answer => answer.NeedsReview);
        Assert.Equal("3", flagged.Label);
        Assert.Equal(0m, flagged.Score);
        Assert.Equal(GradeAssembler.MissingReading + reason, flagged.ReviewReason);
        Assert.Equal(18.5m, outcome.Answers.Sum(answer => answer.Score));
        Assert.Null(outcome.ReviewReason);
    }

    private Task<ScriptGradingOutcome> GradeAsync()
    {
        return Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), ApproveAsync, CancellationToken.None);
    }

    private Task<bool> ApproveAsync(decimal spent, decimal estimate, CancellationToken cancellationToken)
    {
        _approvals.Add((spent, estimate));
        return Task.FromResult(_approve);
    }

    private ScriptGradingPipeline Pipeline()
    {
        return new ScriptGradingPipeline(_model, _pages, _configuration);
    }

    private void Respond(GradingModelResult first, params GradingModelResult[] rest)
    {
        _model.GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>()).Returns(first, rest);
    }

    private static GradingModelResult Result(GradingModelOutcome outcome, string? json, string? detail = null)
    {
        return new GradingModelResult(outcome, json, "req-1", 1_000, 500, detail);
    }
}
