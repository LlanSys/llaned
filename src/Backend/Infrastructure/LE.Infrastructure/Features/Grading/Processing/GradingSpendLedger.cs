using LE.Application.Features.Grading.Common;

namespace LE.Infrastructure.Features.Grading.Processing;

/// <summary>
/// What the scripts of one processing pass may still spend. Each selected script reserves its estimate until its cost
/// is saved. A script that needs one more model call extends its reservation only when the saved spend, every other
/// reservation and its own cost stay within the run and monthly limits. Requests are decided one at a time, so two
/// scripts cannot both take the last of a limit.
/// </summary>
internal sealed class GradingSpendLedger(decimal? runLimit, decimal? monthLimit) : IDisposable
{
    private readonly Dictionary<Guid, (Guid RunId, decimal Amount)> _reserved = [];
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _lock = new();

    public void Reserve(Guid gradeId, Guid runId, decimal amount)
    {
        lock (_lock)
        {
            _reserved[gradeId] = (runId, amount);
        }
    }

    /// <summary>Call once the script's cost is saved (or the script was given up), never before.</summary>
    public void Release(Guid gradeId)
    {
        lock (_lock)
        {
            _reserved.Remove(gradeId);
        }
    }

    /// <summary>Returns the limit that stops the extra call, or null when it was reserved.</summary>
    public async Task<string?> TryExtendAsync(
        Guid gradeId,
        Guid runId,
        decimal spentOnScript,
        decimal estimate,
        Func<CancellationToken, Task<(decimal Run, decimal Month)>> readSavedSpend,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            // Reservations first: a script saved in between is then counted twice for a moment, never missed.
            var (reservedRun, reservedMonth) = ReservedByOthers(gradeId, runId);
            var (savedRun, savedMonth) = await readSavedSpend(cancellationToken).ConfigureAwait(false);
            var reason = GradingCostGuard.Check(
                savedRun + reservedRun + spentOnScript,
                savedMonth + reservedMonth + spentOnScript,
                estimate,
                runLimit,
                monthLimit);

            if (reason is null)
            {
                Reserve(gradeId, runId, spentOnScript + estimate);
            }

            return reason;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
    }

    private (decimal Run, decimal Month) ReservedByOthers(Guid gradeId, Guid runId)
    {
        lock (_lock)
        {
            var others = _reserved.Where(item => item.Key != gradeId).Select(item => item.Value).ToList();
            return (others.Where(item => item.RunId == runId).Sum(item => item.Amount), others.Sum(item => item.Amount));
        }
    }
}
