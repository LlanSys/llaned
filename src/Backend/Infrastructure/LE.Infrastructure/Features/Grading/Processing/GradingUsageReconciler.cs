using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.Grading.Models;
using LE.SharedKernel.Features.Grading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.Grading.Processing;

/// <summary>
/// Compares every graded script on this deployment with the usage ledger, and adds scripts that were not counted and the
/// stored cost of grades made before calls were recorded. A suspended workspace is caught up when it is active again.
/// </summary>
internal sealed partial class GradingUsageReconciler(
    IServiceScopeFactory scopes,
    IUsageRecorder recorder,
    ILogger<GradingUsageReconciler> logger) : IUsageReconciler
{
    private const int PageSize = 500;

    public async Task ReconcileAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> tenants;
        var directoryScope = scopes.CreateAsyncScope();

        await using (directoryScope.ConfigureAwait(false))
        {
            tenants = await directoryScope.ServiceProvider.GetRequiredService<IModuleTenantDirectory>()
                .GetActiveTenantsAsync(GradingAccess.ModuleKey, cancellationToken).ConfigureAwait(false);
        }

        var failures = new List<Exception>();

        foreach (var tenant in tenants)
        {
            try
            {
                await ReconcileTenantAsync(tenant, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One workspace's database must not stop the others from being counted.
                LogFailure(logger, tenant, exception);
                failures.Add(exception);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException("Some workspaces could not be compared with the usage ledger.", failures);
        }
    }

    internal async Task ReconcileTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
        var unit = scope.ServiceProvider.GetRequiredService<IGradingUnitOfWork>();
        var last = Guid.Empty;
        var counted = 0;
        var imported = 0;
        List<GradeUsage> page;

        do
        {
            var after = last;
            page = await unit.ScriptGrades.ListAsync(query => query
                .Where(grade => grade.GradedAt != null && grade.Id.CompareTo(after) > 0)
                .OrderBy(grade => grade.Id)
                .Take(PageSize)
                .Select(grade => new GradeUsage(grade.Id, grade.ScriptId, grade.GradedAt!.Value, grade.StatusDetail == null, grade.Provider, grade.Model,
                    grade.InputTokens, grade.OutputTokens, grade.EstimatedCostUsd)), cancellationToken).ConfigureAwait(false);

            if (page.Count == 0)
            {
                break;
            }

            last = page[^1].Id;
            counted += await recorder.CountScriptsAsync(tenantId, page.Where(grade => grade.Succeeded)
                .Select(grade => new GradedScript(grade.ScriptId, grade.GradedAt)).ToList(), cancellationToken).ConfigureAwait(false);

            imported += await recorder.ImportGradingCostsAsync(tenantId, page
                .Where(grade => MeteredGradingModel.IsPaid(grade.Provider) && grade.Model is not null && grade.InputTokens + grade.OutputTokens > 0)
                .Select(grade => new PastGradingCost(grade.Id, grade.Provider!, grade.Model!, grade.InputTokens, grade.OutputTokens,
                    grade.EstimatedCostUsd, grade.GradedAt)).ToList(), cancellationToken).ConfigureAwait(false);
        }
        while (page.Count == PageSize);

        if (counted + imported > 0)
        {
            LogAdded(logger, tenantId, counted, imported);
        }
    }

    private sealed record GradeUsage(
        Guid Id,
        Guid ScriptId,
        DateTimeOffset GradedAt,
        bool Succeeded,
        string? Provider,
        string? Model,
        long InputTokens,
        long OutputTokens,
        decimal EstimatedCostUsd);

    [LoggerMessage(Level = LogLevel.Information, Message = "Workspace {TenantId}: the ledger was missing {Scripts} graded scripts and {Costs} grading costs; they were added.")]
    private static partial void LogAdded(ILogger logger, Guid tenantId, int scripts, int costs);

    [LoggerMessage(Level = LogLevel.Error, Message = "Workspace {TenantId} could not be compared with the usage ledger; it will be tried again.")]
    private static partial void LogFailure(ILogger logger, Guid tenantId, Exception exception);
}
