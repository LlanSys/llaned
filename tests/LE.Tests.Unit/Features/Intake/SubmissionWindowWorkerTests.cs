using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Intake.Processing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace LE.Tests.Unit.Features.Intake;

/// <summary>The window worker closes due windows on every tick and stays quiet when switched off.</summary>
public sealed class SubmissionWindowWorkerTests
{
    [Fact]
    public async Task EachTickClosesDueWindowsAndAFailedPassIsRetriedOnTheNextTick()
    {
        var clock = new ManualClock();
        var closer = Substitute.For<ISubmissionWindowCloser>();
        var passes = 0;
        var secondPass = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        closer.CloseDueAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            passes++;

            if (passes == 1)
            {
                throw new InvalidOperationException("Database unavailable.");
            }

            secondPass.TrySetResult();
            return Task.FromResult(1);
        });

        using var worker = new SubmissionWindowWorker(closer, Settings(enabled: true), clock, NullLogger<SubmissionWindowWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        var timer = await clock.TimerAsync();
        Assert.Equal(TimeSpan.FromSeconds(60), timer.Period);

        timer.Fire();
        await WaitUntilAsync(() => passes == 1);
        timer.Fire();
        await secondPass.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(2, passes);
    }

    [Fact]
    public async Task ASwitchedOffWorkerNeverCloses()
    {
        var clock = new ManualClock();
        var closer = Substitute.For<ISubmissionWindowCloser>();
        using var worker = new SubmissionWindowWorker(closer, Settings(enabled: false), clock, NullLogger<SubmissionWindowWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        Assert.Empty(clock.Timers);
        await closer.DidNotReceive().CloseDueAsync(Arg.Any<CancellationToken>());
    }

    private static IOptions<IntakeSettings> Settings(bool enabled)
    {
        return Options.Create(new IntakeSettings { Windows = new IntakeWindowSettings { Enabled = enabled, PollSeconds = 60 } });
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    /// <summary>A clock whose timers fire only when the test says so.</summary>
    private sealed class ManualClock : TimeProvider
    {
        private readonly TaskCompletionSource<ManualTimer> _created = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<ManualTimer> Timers { get; } = [];

        public Task<ManualTimer> TimerAsync()
        {
            return _created.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(callback, state, period);
            Timers.Add(timer);
            _created.TrySetResult(timer);
            return timer;
        }
    }

    private sealed class ManualTimer(TimerCallback callback, object? state, TimeSpan period) : ITimer
    {
        public TimeSpan Period { get; } = period;

        public void Fire()
        {
            callback(state);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            return true;
        }

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
