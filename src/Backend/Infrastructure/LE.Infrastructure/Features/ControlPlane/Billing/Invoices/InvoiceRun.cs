using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>Drafts invoices for periods that ended, and issues approved ones when no reference has to be entered.</summary>
internal sealed partial class InvoiceRun(IServiceScopeFactory scopes, InvoiceIssuer issuer, ITaxInvoiceProvider tax, TimeProvider clock, ILogger<InvoiceRun> logger)
{
    /// <summary>Whole days after a period ends in which late records can still arrive.</summary>
    public const int WaitDays = 2;

    /// <summary>Runs for every client, or for one account.</summary>
    public async Task RunAsync(Guid? accountId, CancellationToken cancellationToken)
    {
        var lastDay = BillingCalendar.DayOf(clock.GetUtcNow()).AddDays(-WaitDays - 1);

        // Oldest first, so late usage and the comparison with the last invoice see the earlier ones.
        await ForEachAsync(work => work.BillingPeriods.ListAsync(query => query
            .Where(period => period.State == BillingPeriodState.Open && !period.WaitsForStaff && period.EndsOn <= lastDay
                && (accountId == null || period.BillingAccountId == accountId))
            .OrderBy(period => period.EndsOn).ThenBy(period => period.Id).Select(period => period.Id), cancellationToken), DraftAsync, cancellationToken).ConfigureAwait(false);

        if (tax.NeedsReference)
        {
            return;
        }

        await ForEachAsync(work => work.Invoices.ListAsync(query => query
            .Where(invoice => invoice.State == InvoiceState.Approved && (accountId == null || invoice.BillingAccountId == accountId))
            .OrderBy(invoice => invoice.EndsOn).ThenBy(invoice => invoice.Id).Select(invoice => invoice.Id), cancellationToken), IssueAsync, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string?> DraftAsync(Guid periodId, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var result = await scope.ServiceProvider.GetRequiredService<InvoiceDrafter>().CreateAsync(periodId, "The billing period ended.", cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? null : result.Message;
    }

    private async Task<string?> IssueAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        var result = await issuer.IssueAsync(invoiceId, null, "Approved and ready to send.", cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? null : result.Message;
    }

    /// <summary>One that fails is logged and left for the next run; the others still go ahead.</summary>
    private async Task ForEachAsync(
        Func<IControlPlaneUnitOfWork, Task<List<Guid>>> find,
        Func<Guid, CancellationToken, Task<string?>> handle,
        CancellationToken cancellationToken)
    {
        List<Guid> ids;
        var scope = scopes.CreateAsyncScope();

        await using (scope.ConfigureAwait(false))
        {
            ids = await find(scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>()).ConfigureAwait(false);
        }

        foreach (var id in ids)
        {
            try
            {
                if (await handle(id, cancellationToken).ConfigureAwait(false) is { } problem)
                {
                    LogSkipped(logger, id, problem);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                LogFailure(logger, id, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoicing skipped {ItemId}: {Problem}")]
    private static partial void LogSkipped(ILogger logger, Guid itemId, string problem);

    [LoggerMessage(Level = LogLevel.Error, Message = "Invoicing failed for {ItemId} and will be tried again within the hour.")]
    private static partial void LogFailure(ILogger logger, Guid itemId, Exception exception);
}
