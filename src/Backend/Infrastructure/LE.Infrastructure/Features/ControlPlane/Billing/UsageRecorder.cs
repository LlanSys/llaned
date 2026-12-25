using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

internal sealed partial class UsageRecorder(IServiceScopeFactory scopes, TimeProvider clock, ILogger<UsageRecorder> logger) : IUsageRecorder
{
    /// <summary>Longer than any provider call, so a call still running is never taken for a lost one.</summary>
    internal static readonly TimeSpan AnswerLimit = TimeSpan.FromHours(1);

    private const int SweepSize = 200;

    public async Task<Guid> StartAsync(UsageSource source, int sequence, UsageCall call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(call);
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var now = clock.GetUtcNow();
        var price = await ProviderPriceBook.FindAsync(work, call.Provider, call.Model, call.Unit, now, cancellationToken).ConfigureAwait(false);

        if (price is null)
        {
            LogNoPrice(logger, call.Provider, call.Model);
        }

        var entry = UsageCostEntry.Start(source.TenantId, source.SourceType, source.SourceId,
            $"{source.SourceType}:{source.SourceId:N}:{source.Attempt:N}:{sequence}", call.Provider, call.Model, call.Unit, call.EstimatedInput,
            call.EstimatedOutput, price, now);

        await work.UsageCostEntries.CreateAsync(entry, cancellationToken).ConfigureAwait(false);
        await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return entry.Id;
    }

    public async Task SettleAsync(Guid entryId, UsageReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var entry = await work.UsageCostEntries.FindByIdAsync(entryId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The usage entry is missing.");

        entry.Settle(reading.Input, reading.Output, reading.RequestId, clock.GetUtcNow());
        await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> MarkUnansweredAsync(CancellationToken cancellationToken)
    {
        var marked = 0;
        List<Guid> ids;

        do
        {
            ids = await ListUnansweredAsync(cancellationToken).ConfigureAwait(false);

            foreach (var id in ids)
            {
                marked += await MarkUnknownAsync(id, cancellationToken).ConfigureAwait(false) ? 1 : 0;
            }
        }
        while (ids.Count == SweepSize);

        if (marked > 0)
        {
            LogUnknown(logger, marked);
        }

        return marked;
    }

    public async Task<int> CountScriptsAsync(Guid tenantId, IReadOnlyCollection<GradedScript> scripts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var ids = scripts.Select(script => script.ScriptId).Distinct().ToList();
        var tenant = await work.Tenants.FindByIdAsync(tenantId, cancellationToken).ConfigureAwait(false);

        if (ids.Count == 0 || tenant is not { IsCustomerWorkspace: true })
        {
            return 0;
        }

        var counted = await work.BillableUnitEntries.ListAsync(query => query
            .Where(entry => entry.TenantId == tenantId && entry.Unit == UsageUnits.ScriptGraded && ids.Contains(entry.SourceId))
            .Select(entry => entry.SourceId), cancellationToken).ConfigureAwait(false);

        var missing = scripts.GroupBy(script => script.ScriptId).Where(group => !counted.Contains(group.Key))
            .Select(group => group.MinBy(script => script.GradedAt)!).ToList();

        if (missing.Count == 0)
        {
            return 0;
        }

        var now = clock.GetUtcNow();
        var start = await work.UsageLedgerStart.FirstOrDefaultAsync(item => item.Id == UsageLedgerStart.SingletonId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The usage ledger has no start date. Apply the AddUsageLedger migration.");

        var entries = missing.Select(script => new BillableUnitEntry
        {
            TenantId = tenantId,
            Unit = UsageUnits.ScriptGraded,
            SourceId = script.ScriptId,
            OccurredAt = script.GradedAt,
            RecordedAt = now,
            IsHistorical = script.GradedAt < start.StartedAt
        });

        var added = 0;

        foreach (var entry in entries)
        {
            added += await AddOnceAsync(unit => unit.BillableUnitEntries.CreateAsync(entry, cancellationToken), cancellationToken).ConfigureAwait(false) ? 1 : 0;
        }

        return added;
    }

    public async Task<int> ImportGradingCostsAsync(Guid tenantId, IReadOnlyCollection<PastGradingCost> grades, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(grades);
        var ids = grades.Select(grade => grade.ScriptGradeId).ToList();

        if (ids.Count == 0)
        {
            return 0;
        }

        List<Guid> recorded;
        var scope = scopes.CreateAsyncScope();

        await using (scope.ConfigureAwait(false))
        {
            recorded = await scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>().UsageCostEntries.ListAsync(query => query
                .Where(entry => entry.SourceType == UsageSources.ScriptGrade && ids.Contains(entry.SourceId))
                .Select(entry => entry.SourceId).Distinct(), cancellationToken).ConfigureAwait(false);
        }

        var added = 0;

        foreach (var grade in grades.ExceptBy(recorded, grade => grade.ScriptGradeId))
        {
            var entry = UsageCostEntry.Import(tenantId, UsageSources.ScriptGrade, grade.ScriptGradeId, grade.Provider, grade.Model, grade.InputTokens,
                grade.OutputTokens, grade.EstimatedCostUsd, grade.GradedAt, clock.GetUtcNow());

            added += await AddOnceAsync(unit => unit.UsageCostEntries.CreateAsync(entry, cancellationToken), cancellationToken).ConfigureAwait(false) ? 1 : 0;
        }

        return added;
    }

    private async Task<List<Guid>> ListUnansweredAsync(CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var before = clock.GetUtcNow() - AnswerLimit;
        return await scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>().UsageCostEntries.ListAsync(query => query
            .Where(entry => entry.State == UsageCostState.Started && entry.OccurredAt <= before)
            .OrderBy(entry => entry.OccurredAt)
            .Select(entry => entry.Id)
            .Take(SweepSize), cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> MarkUnknownAsync(Guid id, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var entry = await work.UsageCostEntries.FindByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (entry is not { State: UsageCostState.Started })
        {
            return false;
        }

        try
        {
            entry.MarkUnknown(clock.GetUtcNow());
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another host completed it first.
            return false;
        }
    }

    /// <summary>Adds one row on its own. False when its unique key is already there, for example from another host.</summary>
    private async Task<bool> AddOnceAsync(Func<IControlPlaneUnitOfWork, Task> add, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();

        try
        {
            await add(work).ConfigureAwait(false);
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "There is no price for {Provider} model {Model}. Its calls are recorded without a cost until a price is added.")]
    private static partial void LogNoPrice(ILogger logger, string provider, string model);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Count} paid calls never reported back; they are marked Unknown with an estimated cost.")]
    private static partial void LogUnknown(ILogger logger, int count);
}
