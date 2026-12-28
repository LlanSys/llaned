using LE.Application.Features.ControlPlane.Billing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>
/// Every hour closes calls that never reported back and opens billing periods that have begun. At start and then daily, compares the work done on this deployment
/// with the ledger. All are safe to run on several hosts at once.
/// </summary>
internal sealed partial class UsageLedgerWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<UsageLedgerWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan SweepEvery = TimeSpan.FromHours(1);
    private static readonly TimeSpan ReconcileEvery = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateTimeOffset? reconciledAt = null;
        var delay = FirstDelay;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(delay, clock, stoppingToken).ConfigureAwait(false);
                delay = SweepEvery;
                await RunAsync(services => services.GetRequiredService<IUsageRecorder>().MarkUnansweredAsync(stoppingToken), stoppingToken).ConfigureAwait(false);
                await RunAsync(services => services.GetRequiredService<BillingPeriodOpener>().OpenAsync(null, stoppingToken), stoppingToken).ConfigureAwait(false);
                var now = clock.GetUtcNow();

                if ((reconciledAt is null || now - reconciledAt >= ReconcileEvery)
                    && await RunAsync(services => services.GetRequiredService<IUsageReconciler>().ReconcileAsync(stoppingToken), stoppingToken).ConfigureAwait(false))
                {
                    reconciledAt = now;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown; the next host continues from what is saved.
        }
    }

    private async Task<bool> RunAsync(Func<IServiceProvider, Task> work, CancellationToken cancellationToken)
    {
        try
        {
            var scope = scopes.CreateAsyncScope();
            await using var lifetime = scope.ConfigureAwait(false);
            await work(scope.ServiceProvider).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogFailure(logger, exception);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Usage ledger upkeep failed and will be tried again within the hour.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
