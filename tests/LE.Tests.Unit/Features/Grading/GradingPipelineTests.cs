using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Processing;
using LE.Application.Features.Intake.Grading;
using NSubstitute;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingPipelineTests
{
    private readonly IGradingModel _model = Substitute.For<IGradingModel>();
    private readonly IGradingPageSource _pages = Substitute.For<IGradingPageSource>();
    private readonly IGradingConfiguration _configuration = Substitute.For<IGradingConfiguration>();

    public GradingPipelineTests()
    {
        _model.Provider.Returns("BedrockClaude");
        _model.Model.Returns("anthropic.claude-opus-5-5");
        _configuration.Policy.Returns(GradingPolicy.Default);
        _configuration.PriceFor(Arg.Any<string>()).Returns(new ModelPrice(4m, 20m));
        _pages.LoadAsync(Arg.Any<ScriptForGrading>(), Arg.Any<CancellationToken>())
            .Returns([new GradingPageImage(1, new byte[] { 1 }, 10, 14), new GradingPageImage(2, new byte[] { 2 }, 10, 14)]);
    }

    [Fact]
    public async Task OneCallGradesEveryTargetAndRecordsTheAudit()
    {
        Respond(Result(GradingModelOutcome.Completed, GradingTestData.PerfectJson()));

        var outcome = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), CancellationToken.None);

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
        var recovered = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), CancellationToken.None);
        Assert.Null(recovered.ReviewReason);
        Assert.Equal(2_000, recovered.Audit.InputTokens);

        _model.ClearReceivedCalls();
        Respond(Result(GradingModelOutcome.Completed, "not json"), Result(GradingModelOutcome.Completed, "{\"answers\":5}"));
        var failed = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), CancellationToken.None);

        Assert.Contains("retried once", failed.ReviewReason, StringComparison.Ordinal);
        Assert.All(failed.Answers, answer => Assert.True(answer.NeedsReview && answer.Score == 0m));
        await _model.Received(2).GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ARefusalLeavesTheScriptForReviewWithoutRetrying()
    {
        Respond(Result(GradingModelOutcome.Refused, null, "cyber"));

        var outcome = await Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), CancellationToken.None);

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
            Pipeline().GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(), CancellationToken.None));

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

        var outcome = await Pipeline().GradeAsync(objective, GradingTestData.Script("PdfText", answers), CancellationToken.None);

        Assert.Equal(ScriptGradingPipeline.DeterministicProvider, outcome.Audit.Provider);
        Assert.Equal(2m, outcome.Answers.Sum(answer => answer.Score));
        await _model.DidNotReceive().GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>());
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
