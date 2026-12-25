using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Processing;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Configuration;
using LE.SharedKernel.Features.Grading;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Processing;

/// <summary>
/// Grades due scripts per workspace, following the Intake worker's durable lease and retry pattern. Each pass
/// selects due grades of active runs, applies the cost guard (pausing a run before its estimated spend would pass the
/// per-run or monthly limit), grades up to MaxParallelCalls scripts at once in their own scopes, then refreshes each
/// active run's tally. A follow-up call for left-out answers obeys the same limits. Transient provider failures retry
/// with backoff; credential and access failures do not.
/// </summary>
internal sealed partial class ScriptGradingProcessor(
    IServiceScopeFactory scopes,
    IOptions<GradingSettings> options,
    IGradingConfiguration configuration,
    IUsageRecorder usage,
    TimeProvider clock,
    ILogger<ScriptGradingProcessor> logger) : IScriptGradingProcessor
{
    public async Task<int> ProcessDueAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> tenants;
        var directoryScope = scopes.CreateAsyncScope();

        await using (directoryScope.ConfigureAwait(false))
        {
            tenants = await directoryScope.ServiceProvider.GetRequiredService<IModuleTenantDirectory>()
                .GetActiveTenantsAsync(GradingAccess.ModuleKey, cancellationToken).ConfigureAwait(false);
        }

        var advanced = 0;

        foreach (var tenant in tenants)
        {
            advanced += await ProcessTenantAsync(tenant, cancellationToken).ConfigureAwait(false);
        }

        return advanced;
    }

    public async Task<int> ProcessTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        using var ledger = new GradingSpendLedger(configuration.MaxRunCostUsd, configuration.MonthlyBudgetUsd);
        var (selected, activeRuns) = await SelectAsync(tenantId, ledger, cancellationToken).ConfigureAwait(false);
        var advanced = 0;

        await Parallel.ForEachAsync(selected, new ParallelOptions
        {
            MaxDegreeOfParallelism = options.Value.Processing.MaxParallelCalls,
            CancellationToken = cancellationToken
        }, async (gradeId, token) =>
        {
            try
            {
                if (await GradeAsync(tenantId, gradeId, ledger, token).ConfigureAwait(false))
                {
                    Interlocked.Increment(ref advanced);
                }
            }
            finally
            {
                ledger.Release(gradeId);
            }
        }).ConfigureAwait(false);

        foreach (var runId in activeRuns)
        {
            await RefreshRunAsync(tenantId, runId, cancellationToken).ConfigureAwait(false);
        }

        return advanced;
    }

    /// <summary>Due grades of active runs within the cost limits; runs that would go over are paused.</summary>
    private async Task<(List<Guid> Selected, List<Guid> ActiveRuns)> SelectAsync(
        Guid tenantId,
        GradingSpendLedger ledger,
        CancellationToken cancellationToken)
    {
        var settings = options.Value.Processing;
        var scope = CreateScope(tenantId);
        await using var lifetime = scope.ConfigureAwait(false);
        var unit = scope.ServiceProvider.GetRequiredService<IGradingUnitOfWork>();
        var now = clock.GetUtcNow();

        var runs = await unit.Runs.ListAsync(query => query.Where(run => run.Status == GradingRunStatus.Queued || run.Status == GradingRunStatus.Running),
            cancellationToken).ConfigureAwait(false);

        if (runs.Count == 0)
        {
            return ([], []);
        }

        var runIds = runs.Select(run => run.Id).ToList();
        var candidates = await unit.ScriptGrades.ListAsync(query => query
            .Where(grade => runIds.Contains(grade.RunId) && grade.Status == ScriptGradeStatus.Pending
                && grade.NextAttemptAt != null && grade.NextAttemptAt <= now && (grade.LeaseUntil == null || grade.LeaseUntil <= now))
            .OrderBy(grade => grade.NextAttemptAt).ThenBy(grade => grade.Id)
            .Take(settings.BatchSize)
            .Select(grade => new Candidate(grade.Id, grade.RunId, grade.PageCount, grade.Attempts)), cancellationToken).ConfigureAwait(false);

        var monthSpent = await MonthSpendAsync(unit, now, cancellationToken).ConfigureAwait(false);
        var runSpent = await RunSpendAsync(unit, runIds, cancellationToken).ConfigureAwait(false);

        var selected = new List<Guid>();
        var reservedRun = new Dictionary<Guid, decimal>();
        var reservedMonth = 0m;
        var pauses = new Dictionary<Guid, string>();
        var begun = new HashSet<Guid>();
        var prices = new Dictionary<(string Provider, string Model), ModelPrice>();

        foreach (var model in runs.Select(run => (run.Provider, run.Model)).Distinct())
        {
            prices[model] = await configuration.PriceForAsync(model.Provider, model.Model, cancellationToken).ConfigureAwait(false);
        }

        foreach (var candidate in candidates)
        {
            if (pauses.ContainsKey(candidate.RunId))
            {
                continue;
            }

            var run = runs.First(item => item.Id == candidate.RunId);
            var (input, output) = configuration.EstimateTokens(candidate.PageCount);
            var estimate = candidate.Attempts >= settings.MaxAttempts ? 0m : prices[(run.Provider, run.Model)].Cost(input, output);
            var spent = runSpent.GetValueOrDefault(run.Id) + reservedRun.GetValueOrDefault(run.Id);

            if (GradingCostGuard.Check(spent, monthSpent + reservedMonth, estimate, configuration.MaxRunCostUsd, configuration.MonthlyBudgetUsd) is { } reason)
            {
                pauses[run.Id] = reason;
                continue;
            }

            reservedRun[run.Id] = reservedRun.GetValueOrDefault(run.Id) + estimate;
            reservedMonth += estimate;
            ledger.Reserve(candidate.Id, run.Id, estimate);
            selected.Add(candidate.Id);

            if (run.Status == GradingRunStatus.Queued)
            {
                begun.Add(run.Id);
            }
        }

        if (pauses.Count > 0 || begun.Count > 0)
        {
            try
            {
                foreach (var runId in pauses.Keys.Union(begun))
                {
                    var tracked = await unit.Runs.LoadAsync(runId, cancellationToken).ConfigureAwait(false);

                    if (tracked is null)
                    {
                        continue;
                    }

                    if (pauses.TryGetValue(runId, out var detail))
                    {
                        tracked.Pause(detail, now);
                        LogPaused(logger, runId, detail);
                    }
                    else
                    {
                        tracked.Begin(now);
                    }
                }

                await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                LogConflict(logger, tenantId, exception);
                return ([], []);
            }
        }

        // Scripts already within the limit are graded; a paused run keeps its other pending grades until a person resumes it.
        return (selected, runIds);
    }

    /// <summary>The workspace's saved grading spend since the first of the month (UTC).</summary>
    private static async Task<decimal> MonthSpendAsync(IGradingUnitOfWork unit, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        return (await unit.ScriptGrades.ListAsync(query => query.Where(grade => grade.CreatedAt >= monthStart && grade.EstimatedCostUsd > 0)
            .Select(grade => grade.EstimatedCostUsd), cancellationToken).ConfigureAwait(false)).Sum();
    }

    private static async Task<Dictionary<Guid, decimal>> RunSpendAsync(IGradingUnitOfWork unit, List<Guid> runIds, CancellationToken cancellationToken)
    {
        return (await unit.ScriptGrades.ListAsync(query => query.Where(grade => runIds.Contains(grade.RunId) && grade.EstimatedCostUsd > 0)
                .Select(grade => new RunSpend(grade.RunId, grade.EstimatedCostUsd)), cancellationToken).ConfigureAwait(false))
            .GroupBy(item => item.RunId).ToDictionary(group => group.Key, group => group.Sum(item => item.Cost));
    }

    private async Task<bool> GradeAsync(Guid tenantId, Guid gradeId, GradingSpendLedger ledger, CancellationToken cancellationToken)
    {
        var settings = options.Value.Processing;
        var scope = CreateScope(tenantId);
        await using var lifetime = scope.ConfigureAwait(false);
        var services = scope.ServiceProvider;
        var unit = services.GetRequiredService<IGradingUnitOfWork>();

        try
        {
            var grade = await unit.ScriptGrades.LoadAsync(gradeId, cancellationToken).ConfigureAwait(false);

            if (grade is null)
            {
                return false;
            }

            var leaseId = Guid.CreateVersion7();

            if (!grade.TryBeginGrading(leaseId, clock.GetUtcNow(), TimeSpan.FromSeconds(settings.LeaseSeconds), settings.MaxAttempts))
            {
                if (grade.FailExhausted(clock.GetUtcNow(), settings.MaxAttempts))
                {
                    await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
                    return true;
                }

                return false;
            }

            // Persisting the lease fences other workers before the slow model call starts.
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            services.GetRequiredService<IUsageMeter>().Begin(new UsageSource(tenantId, UsageSources.ScriptGrade, grade.Id, leaseId));

            try
            {
                await GradeLeasedAsync(services, unit, grade, leaseId, ledger, cancellationToken).ConfigureAwait(false);
            }
            catch (UsageNotRecordedException exception)
            {
                // Nothing was sent, so this is not one of the script's attempts.
                LogUsageNotRecorded(logger, gradeId, exception);
                grade.Defer(leaseId, clock.GetUtcNow().AddMinutes(1), "Grading is waiting for the usage ledger.");
            }
            catch (GradingModelException exception) when (exception.Kind != GradingFailureKind.Transient)
            {
                LogNotRetried(logger, gradeId, exception.Kind, exception);
                grade.Fail(leaseId, exception.Message, null);
            }
            catch (Exception exception) when (exception is not OperationCanceledException && exception is not DbUpdateException)
            {
                LogRetry(logger, gradeId, grade.Attempts, exception);
                var now = clock.GetUtcNow();
                DateTimeOffset? retryAt = grade.Attempts < settings.MaxAttempts
                    ? now.AddSeconds(Math.Min(900, 30 * Math.Pow(2, grade.Attempts - 1)))
                    : null;

                grade.Retry(leaseId, retryAt, exception is GradingModelException ? exception.Message : "Grading failed. Retrying.");
            }

            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await CountAsync(tenantId, grade, cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Another worker, a cancellation or a re-grade owns the newer revision.
            LogConflict(logger, gradeId, exception);
            return false;
        }
    }

    /// <summary>Counts the script for billing. The grade is already saved, so a failure here is left to the daily comparison.</summary>
    private async Task CountAsync(Guid tenantId, ScriptGrade grade, CancellationToken cancellationToken)
    {
        if (!grade.IsSuccessful)
        {
            return;
        }

        try
        {
            await usage.CountScriptsAsync(tenantId, [new GradedScript(grade.ScriptId, grade.GradedAt!.Value)], cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotCounted(logger, grade.Id, exception);
        }
    }

    private async Task GradeLeasedAsync(
        IServiceProvider services,
        IGradingUnitOfWork unit,
        ScriptGrade grade,
        Guid leaseId,
        GradingSpendLedger ledger,
        CancellationToken cancellationToken)
    {
        var run = await unit.Runs.LoadAsync(grade.RunId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The grade's run is missing.");

        if (run.Status == GradingRunStatus.Cancelled)
        {
            grade.Defer(leaseId, clock.GetUtcNow().AddMinutes(1), "The run was cancelled.");
            return;
        }

        var sender = services.GetRequiredService<ISender>();
        var scheme = (await sender.Send(new GetMarkingSchemeForGradingQuery(grade.ExamId, grade.SchemeVersion), cancellationToken).ConfigureAwait(false)).Data;

        if (scheme is null)
        {
            grade.Fail(leaseId, "The marking scheme version could not be read.", null);
            return;
        }

        var batch = (await sender.Send(new GetScriptsForGradingQuery(grade.BatchId, [grade.ScriptId]), cancellationToken).ConfigureAwait(false)).Data;
        var script = batch is { Scripts.Count: > 0 } ? batch.Scripts[0] : null;

        if (script is null)
        {
            grade.Fail(leaseId, "The script is no longer ready for grading.", null);
            return;
        }

        var outcome = await services.GetRequiredService<ScriptGradingPipeline>().GradeAsync(scheme, script, ApproveFollowUpAsync, cancellationToken)
            .ConfigureAwait(false);

        await RecordAsync(unit, grade, leaseId, outcome, cancellationToken).ConfigureAwait(false);
        LogGraded(logger, grade.Id, outcome.Audit.Provider, outcome.Audit.InputTokens, outcome.Audit.OutputTokens, outcome.Audit.EstimatedCostUsd);

        async Task<bool> ApproveFollowUpAsync(decimal spent, decimal estimate, CancellationToken token)
        {
            var reason = await ledger.TryExtendAsync(grade.Id, grade.RunId, spent, estimate, ReadSpendAsync, token).ConfigureAwait(false);

            if (reason is null)
            {
                LogFollowUp(logger, grade.Id, estimate);
                return true;
            }

            LogFollowUpRefused(logger, grade.Id, estimate);
            return false;
        }

        async Task<(decimal Run, decimal Month)> ReadSpendAsync(CancellationToken token)
        {
            var runSpent = await RunSpendAsync(unit, [grade.RunId], token).ConfigureAwait(false);
            return (runSpent.GetValueOrDefault(grade.RunId), await MonthSpendAsync(unit, clock.GetUtcNow(), token).ConfigureAwait(false));
        }
    }

    /// <summary>
    /// Supersedes the script's earlier current grades and records this one in one transaction; the current-grade index
    /// allows one per script and scheme version, so the older ones are saved first.
    /// </summary>
    private async Task RecordAsync(IGradingUnitOfWork unit, ScriptGrade grade, Guid leaseId, ScriptGradingOutcome outcome, CancellationToken cancellationToken)
    {
        var earlierIds = await unit.ScriptGrades.ListAsync(query => query
            .Where(item => item.ScriptId == grade.ScriptId && item.IsCurrent && item.Id != grade.Id && item.SchemeVersion <= grade.SchemeVersion)
            .Select(item => item.Id), cancellationToken).ConfigureAwait(false);

        await unit.ExecuteInTransactionAsync(async () =>
        {
            foreach (var earlierId in earlierIds)
            {
                var earlier = await unit.ScriptGrades.LoadAsync(earlierId, cancellationToken).ConfigureAwait(false);
                earlier?.Supersede();
            }

            if (earlierIds.Count > 0)
            {
                await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }

            grade.RecordGrade(leaseId, outcome.MaxMarks, outcome.Answers, outcome.ReviewReason, outcome.Audit, clock.GetUtcNow());
            return await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task RefreshRunAsync(Guid tenantId, Guid runId, CancellationToken cancellationToken)
    {
        var scope = CreateScope(tenantId);
        await using var lifetime = scope.ConfigureAwait(false);
        var unit = scope.ServiceProvider.GetRequiredService<IGradingUnitOfWork>();

        try
        {
            var run = await unit.Runs.LoadAsync(runId, cancellationToken).ConfigureAwait(false);

            if (run is null || run.IsFinished)
            {
                return;
            }

            await RefreshAsync(unit, run, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            LogConflict(logger, runId, exception);
        }
    }

    internal static async Task RefreshAsync(IGradingUnitOfWork unit, GradingRun run, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rows = await unit.ScriptGrades.ListAsync(query => query.Where(grade => grade.RunId == run.Id)
            .Select(grade => new ScriptGradeRow(grade.Id, grade.RunId, grade.ScriptId, grade.StudentId, grade.RegistrationNumber, grade.Status,
                grade.StatusDetail, grade.TotalMarks, grade.MaxMarks, grade.ReviewCount, grade.IsCurrent, grade.SchemeVersion, grade.PageCount,
                grade.InputTokens, grade.OutputTokens, grade.EstimatedCostUsd, grade.CreatedAt, grade.GradedAt)), cancellationToken).ConfigureAwait(false);

        run.Refresh(GradingRunTallies.Compute(rows), now);
    }

    private AsyncServiceScope CreateScope(Guid tenantId)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
        return scope;
    }

    private sealed record Candidate(Guid Id, Guid RunId, int PageCount, int Attempts);

    private sealed record RunSpend(Guid RunId, decimal Cost);

    [LoggerMessage(Level = LogLevel.Information, Message = "Script grade {ScriptGradeId} graded by {Provider}: {InputTokens} input and {OutputTokens} output tokens, estimated ${Cost}.")]
    private static partial void LogGraded(ILogger logger, Guid scriptGradeId, string provider, long inputTokens, long outputTokens, decimal cost);

    [LoggerMessage(Level = LogLevel.Information, Message = "Script grade {ScriptGradeId} has answers the model left out; asking once more, estimated ${Estimate}.")]
    private static partial void LogFollowUp(ILogger logger, Guid scriptGradeId, decimal estimate);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Script grade {ScriptGradeId} has answers the model left out; not asked again because ${Estimate} more could pass a cost limit.")]
    private static partial void LogFollowUpRefused(ILogger logger, Guid scriptGradeId, decimal estimate);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Grading run {RunId} paused by the cost guard: {Detail}")]
    private static partial void LogPaused(ILogger logger, Guid runId, string detail);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Script grade {ScriptGradeId} attempt {Attempt} failed; it will be retried or marked failed.")]
    private static partial void LogRetry(ILogger logger, Guid scriptGradeId, int attempt, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Script grade {ScriptGradeId} failed with a {Kind} error and will not be retried.")]
    private static partial void LogNotRetried(ILogger logger, Guid scriptGradeId, GradingFailureKind kind, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Script grade {ScriptGradeId} was not sent to the model because the usage ledger could not record the call.")]
    private static partial void LogUsageNotRecorded(ILogger logger, Guid scriptGradeId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Script grade {ScriptGradeId} was saved but not counted for billing; the daily comparison will add it.")]
    private static partial void LogNotCounted(ILogger logger, Guid scriptGradeId, Exception exception);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Grading record {Id} superseded by another operation.")]
    private static partial void LogConflict(ILogger logger, Guid id, Exception exception);
}
