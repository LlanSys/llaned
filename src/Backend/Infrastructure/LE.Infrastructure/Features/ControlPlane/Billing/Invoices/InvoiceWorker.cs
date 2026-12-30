using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>Sends due invoice emails every minute, and drafts and issues invoices every hour. Safe on several hosts at once.</summary>
internal sealed partial class InvoiceWorker(InvoiceRun run, InvoiceMailer mailer, TimeProvider clock, ILogger<InvoiceWorker> logger) : BackgroundService
{
    private static readonly TimeSpan SendEvery = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RunEvery = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateTimeOffset? ranAt = null;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(SendEvery, clock, stoppingToken).ConfigureAwait(false);
                var now = clock.GetUtcNow();

                if (ranAt is null || now - ranAt >= RunEvery)
                {
                    ranAt = now;
                    await TryAsync(token => run.RunAsync(null, token), stoppingToken).ConfigureAwait(false);
                }

                await TryAsync(mailer.SendDueAsync, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown; the next host continues from what is saved.
        }
    }

    private async Task TryAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        try
        {
            await work(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogFailure(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Invoicing upkeep failed and will be tried again.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
