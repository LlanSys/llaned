using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Students;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Features.Intake;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.Intake.Processing;

/// <summary>
/// Closes due student windows per workspace, each in its own tenant scope and commit. A window the lecturer closed
/// or extended in the meantime is left alone: the decision is re-checked on the loaded batch, and a concurrent
/// change loses the revision check.
/// </summary>
internal sealed partial class SubmissionWindowCloser(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<SubmissionWindowCloser> logger) : ISubmissionWindowCloser
{
    public async Task<int> CloseDueAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> tenants;
        var directoryScope = scopes.CreateAsyncScope();

        await using (directoryScope.ConfigureAwait(false))
        {
            tenants = await directoryScope.ServiceProvider.GetRequiredService<IModuleTenantDirectory>()
                .GetActiveTenantsAsync(IntakeAccess.ModuleKey, cancellationToken).ConfigureAwait(false);
        }

        var closed = 0;

        foreach (var tenant in tenants)
        {
            closed += await CloseTenantAsync(tenant, cancellationToken).ConfigureAwait(false);
        }

        return closed;
    }

    public async Task<int> CloseTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        List<Guid> ids;
        var now = clock.GetUtcNow();
        var listScope = CreateScope(tenantId);

        await using (listScope.ConfigureAwait(false))
        {
            // DueAt <= now is the cheap necessary condition; the grace period is checked on each loaded window.
            ids = await listScope.ServiceProvider.GetRequiredService<IIntakeUnitOfWork>().Batches.ListAsync(query => query
                .Where(batch => batch.Source == IntakeBatchSource.StudentSubmission && batch.Status == IntakeBatchStatus.Open
                    && batch.DueAt != null && batch.DueAt <= now)
                .OrderBy(batch => batch.DueAt).ThenBy(batch => batch.Id)
                .Take(100)
                .Select(batch => batch.Id), cancellationToken).ConfigureAwait(false);
        }

        var closed = 0;

        foreach (var id in ids)
        {
            if (await CloseAsync(tenantId, id, cancellationToken).ConfigureAwait(false))
            {
                closed++;
            }
        }

        return closed;
    }

    private async Task<bool> CloseAsync(Guid tenantId, Guid batchId, CancellationToken cancellationToken)
    {
        var scope = CreateScope(tenantId);
        await using var lifetime = scope.ConfigureAwait(false);
        var unit = scope.ServiceProvider.GetRequiredService<IIntakeUnitOfWork>();

        try
        {
            var batch = await unit.Batches.LoadAsync(batchId, cancellationToken).ConfigureAwait(false);
            var now = clock.GetUtcNow();

            if (batch is null || !batch.IsDueToClose(now))
            {
                return false;
            }

            if (await LatestUploadPerStudent.EnforceAsync(unit, batch.Id, ICurrentActorProvider.SystemActor, now, cancellationToken)
                .ConfigureAwait(false) > 0)
            {
                await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }

            var statuses = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchId == batch.Id).Select(script => script.Status),
                cancellationToken).ConfigureAwait(false);

            batch.CloseWindow(ICurrentActorProvider.SystemActor, statuses, now);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            LogClosed(logger, batchId, batch.Status.ToString(), statuses.Count);
            return true;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            LogConflict(logger, batchId, exception);
            return false;
        }
        catch (IntakeRuleException exception)
        {
            LogRefused(logger, batchId, exception);
            return false;
        }
    }

    private AsyncServiceScope CreateScope(Guid tenantId)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
        return scope;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Submission window {BatchId} closed at its deadline as {Status} with {Scripts} uploads.")]
    private static partial void LogClosed(ILogger logger, Guid batchId, string status, int scripts);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Submission window {BatchId} changed while closing; the next pass re-checks it.")]
    private static partial void LogConflict(ILogger logger, Guid batchId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Submission window {BatchId} could not be closed.")]
    private static partial void LogRefused(ILogger logger, Guid batchId, Exception exception);
}
