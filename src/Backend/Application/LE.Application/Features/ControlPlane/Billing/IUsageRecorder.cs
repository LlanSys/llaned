namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>
/// Writes the usage ledger. Every method saves on its own connection to the platform database, apart from the caller's
/// unit of work, so the record survives when the caller's work fails.
/// </summary>
public interface IUsageRecorder
{
    /// <summary>Saves the call before it is made, with the price that applies now. Returns the entry's id.</summary>
    Task<Guid> StartAsync(UsageSource source, int sequence, UsageCall call, CancellationToken cancellationToken);

    /// <summary>Completes the entry with what the call really used.</summary>
    Task SettleAsync(Guid entryId, UsageReading reading, CancellationToken cancellationToken);

    /// <summary>Marks calls that never reported back within an hour as Unknown, with an estimated cost.</summary>
    Task<int> MarkUnansweredAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Adds the scripts that are not counted yet. Demo and platform workspaces are never counted; scripts graded before
    /// the ledger began are marked historical. Returns how many were added.
    /// </summary>
    Task<int> CountScriptsAsync(Guid tenantId, IReadOnlyCollection<GradedScript> scripts, CancellationToken cancellationToken);

    /// <summary>Adds the stored cost of grades that have no recorded calls. Returns how many were added.</summary>
    Task<int> ImportGradingCostsAsync(Guid tenantId, IReadOnlyCollection<PastGradingCost> grades, CancellationToken cancellationToken);
}
