using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Processing;

/// <summary>Closes due submission windows every Intake:Windows:PollSeconds when Intake:Windows:Enabled is true.</summary>
internal sealed partial class SubmissionWindowWorker(
    ISubmissionWindowCloser closer,
    IOptions<IntakeSettings> options,
    TimeProvider clock,
    ILogger<SubmissionWindowWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value.Windows;

        if (!settings.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollSeconds), clock);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                try
                {
                    await closer.CloseDueAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    LogFailure(logger, exception);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown; a window left open past its deadline closes on the next start.
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Closing due submission windows failed; they will be retried on the next pass.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
