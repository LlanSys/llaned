using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;

namespace LE.Application.Features.Intake.Common;

/// <summary>
/// Re-derives a batch status from its scripts after a script changes. The changed script's in-memory status is
/// used in place of its stored one, because it is saved in the same commit. The caller commits.
/// </summary>
public static class IntakeBatchProgress
{
    public static async Task RefreshAsync(IIntakeUnitOfWork unit, Script changed, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(changed);
        var batch = await unit.Batches.LoadAsync(changed.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return;
        }

        var others = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchId == changed.BatchId && script.Id != changed.Id)
            .Select(script => script.Status), cancellationToken).ConfigureAwait(false);

        others.Add(changed.Status);
        batch.Reevaluate(others, now);
    }
}
