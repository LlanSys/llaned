using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Processing;
using LE.Application.Features.Intake.Grading;
using LE.Infrastructure.Features.ControlPlane.Billing;
using LE.Infrastructure.Features.Grading.Models;
using LE.Tests.Unit.Features.Grading;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class UsageMeterTests
{
    private static readonly UsageCall Call = new("BedrockNova", "nova", "token", 100, 50);

    private readonly RecordingUsageRecorder _recorder = new();

    [Fact]
    public async Task TheCallIsSavedBeforeItIsMadeAndCompletedWithWhatItUsed()
    {
        var savedFirst = false;
        var result = await MeasureAsync(_ =>
        {
            savedFirst = _recorder.Calls is [{ Reading: null }];
            return Task.FromResult("answer");
        });

        Assert.Equal("answer", result);
        Assert.True(savedFirst);
        Assert.Equal(new UsageReading(7, 3, "req"), Assert.Single(_recorder.Calls).Reading);
    }

    [Fact]
    public async Task NoCallIsMadeWhenItCannotBeSaved()
    {
        _recorder.FailStart = true;
        var sent = false;

        await Assert.ThrowsAsync<UsageNotRecordedException>(() => MeasureAsync(_ =>
        {
            sent = true;
            return Task.FromResult("answer");
        }));

        Assert.False(sent);
    }

    [Fact]
    public async Task ARefusedCallCostsNothingAndALostOneStaysOpen()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => MeasureAsync(_ => throw new InvalidDataException()));
        Assert.Equal(UsageReading.NotCharged, _recorder.Calls[0].Reading);

        await Assert.ThrowsAsync<TimeoutException>(() => MeasureAsync(_ => throw new TimeoutException()));
        Assert.Null(_recorder.Calls[1].Reading);
    }

    [Fact]
    public async Task AnAnswerAlreadyPaidForSurvivesALedgerFaultAndAStoppingHost()
    {
        _recorder.FailSettle = true;
        Assert.Equal("answer", await MeasureAsync(_ => Task.FromResult("answer")));

        _recorder.FailSettle = false;
        using var stopping = new CancellationTokenSource();
        Assert.Equal("answer", await MeasureAsync(async _ =>
        {
            await stopping.CancelAsync();
            return "answer";
        }, stopping.Token));

        Assert.NotNull(_recorder.Calls[1].Reading);
    }

    [Fact]
    public async Task ACallWithoutNamedWorkIsRefused()
    {
        var meter = new UsageMeter(_recorder, NullLogger<UsageMeter>.Instance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => meter.MeasureAsync(Call, _ => Task.FromResult(1), _ => UsageReading.NotCharged, _ => false,
            CancellationToken.None));
    }

    [Fact]
    public async Task AFailedSecondGradingCallStillRecordsTheFirst()
    {
        var model = Substitute.For<IGradingModel>();
        model.Provider.Returns("BedrockNova");
        model.Model.Returns("us.amazon.nova-2-lite-v1:0");
        model.GradeAsync(Arg.Any<GradingModelRequest>(), Arg.Any<CancellationToken>()).Returns(
            _ => new GradingModelResult(GradingModelOutcome.Completed, "not json", "req-1", 1_000, 500, null),
            _ => throw new GradingModelException(GradingFailureKind.Transient, "Timed out."));

        var configuration = Substitute.For<IGradingConfiguration>();
        configuration.Policy.Returns(GradingPolicy.Default);
        configuration.PriceForAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ModelPrice(1m, 1m));
        configuration.EstimateTokens(Arg.Any<int>()).Returns((12_000L, 8_000L));
        var pages = Substitute.For<IGradingPageSource>();
        pages.LoadAsync(Arg.Any<ScriptForGrading>(), Arg.Any<CancellationToken>()).Returns([new GradingPageImage(1, new byte[] { 1 }, 10, 14)]);
        var pipeline = new ScriptGradingPipeline(new MeteredGradingModel(model, Meter(), configuration), pages, configuration);

        await Assert.ThrowsAsync<GradingModelException>(() => pipeline.GradeAsync(GradingTestData.Scheme(), GradingTestData.Script(),
            (_, _, _) => Task.FromResult(true), CancellationToken.None));

        Assert.Equal([1, 2], _recorder.Calls.Select(call => call.Sequence));
        Assert.Equal(new UsageReading(1_000, 500, "req-1"), _recorder.Calls[0].Reading);
        Assert.Null(_recorder.Calls[1].Reading);
        Assert.Equal(12_000, _recorder.Calls[1].Call.EstimatedInput);
    }

    [Theory]
    [InlineData("BedrockNova", true)]
    [InlineData("AnthropicApi", true)]
    [InlineData("Fake", false)]
    [InlineData("None", false)]
    [InlineData("Deterministic", false)]
    [InlineData(null, false)]
    public void OnlyProvidersThatChargeAreRecorded(string? provider, bool paid)
    {
        Assert.Equal(paid, MeteredGradingModel.IsPaid(provider));
    }

    private Task<string> MeasureAsync(Func<CancellationToken, Task<string>> send, CancellationToken cancellationToken = default)
    {
        return Meter().MeasureAsync(Call, send, _ => new UsageReading(7, 3, "req"), exception => exception is InvalidDataException, cancellationToken);
    }

    private UsageMeter Meter()
    {
        var meter = new UsageMeter(_recorder, NullLogger<UsageMeter>.Instance);
        meter.Begin(new UsageSource(Guid.CreateVersion7(), UsageSources.ScriptGrade, Guid.CreateVersion7(), Guid.CreateVersion7()));
        return meter;
    }
}
