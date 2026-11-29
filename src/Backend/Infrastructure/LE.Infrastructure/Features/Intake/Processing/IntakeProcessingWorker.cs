using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Processing;

/// <summary>Polls for due scripts when Intake:Processing:Enabled is true. Leases are durable, so a stopped host loses no work.</summary>
internal sealed partial class IntakeProcessingWorker(
    IIntakeScriptProcessor processor,
    IOptions<IntakeSettings> options,
    TimeProvider clock,
    ILogger<IntakeProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value.Processing;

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
                    await processor.ProcessDueAsync(stoppingToken).ConfigureAwait(false);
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
            // Normal host shutdown leaves durable leases recoverable by the next worker.
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Intake processing pass failed; due scripts will be picked up on the next pass.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
