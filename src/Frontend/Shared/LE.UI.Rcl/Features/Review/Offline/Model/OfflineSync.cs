using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// How a copy on the device follows the server: which changes to send, what each sync result does to the copy and its
/// scripts, and how the lecturer settles a conflict. The scripts dictionary holds the server's version of each script;
/// the lecturer's pending changes are applied on top only for display (<see cref="LocalReview.View"/>).
/// </summary>
public static class OfflineSync
{
    /// <summary>The changes to send, oldest first. Conflicts wait for the lecturer and refused changes are not sent again.</summary>
    public static IReadOnlyList<OfflineChangeRequest> Pending(OfflineCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return copy.Changes.Where(change => change.State == OfflineChangeStates.Pending).Select(change => change.ToRequest(copy.CheckoutId)).ToList();
    }

    /// <summary>
    /// Takes one sync's results for this copy. Accepted changes leave the queue and the server's script replaces the local
    /// one; a conflict keeps the lecturer's change beside the server's script; a refusal keeps the change with the reason.
    /// The copy's state (expiry, or that it ended) comes last.
    /// </summary>
    public static OfflineSyncResult Apply(
        OfflineCopy copy,
        IDictionary<Guid, ReviewScriptDetailResponse> scripts,
        IEnumerable<OfflineChangeResultResponse> results,
        OfflineCheckoutStateResponse? state)
    {
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(scripts);
        ArgumentNullException.ThrowIfNull(results);

        var changed = new HashSet<Guid>();
        int applied = 0, conflicts = 0, refused = 0;

        foreach (var result in results.Where(item => item.CheckoutId == copy.CheckoutId))
        {
            var change = copy.Changes.FirstOrDefault(item => string.Equals(item.Key, result.IdempotencyKey, StringComparison.Ordinal));

            if (change is null)
            {
                continue;
            }

            switch (result.Outcome)
            {
                case OfflineMarking.Applied or OfflineMarking.AlreadyApplied:
                    copy.Changes.Remove(change);
                    Accept(scripts, change, result);
                    changed.Add(change.ScriptId);
                    applied++;
                    break;
                case OfflineMarking.Conflict:
                    change.State = OfflineChangeStates.Conflict;
                    change.Message = result.Message;
                    change.Theirs = result.Script;
                    conflicts++;
                    break;
                default:
                    change.State = OfflineChangeStates.Refused;
                    change.Message = result.Message ?? "This change was refused.";
                    refused++;
                    break;
            }
        }

        if (state is not null)
        {
            copy.Apply(state);
        }

        return new OfflineSyncResult(applied, conflicts, refused, state?.Wipe == true, changed);
    }

    /// <summary>
    /// Settles a conflict. Keep Mine takes the server's script and sends the change again on its version, under a new key;
    /// Use Theirs takes the server's script and drops the change.
    /// </summary>
    public static bool Resolve(OfflineCopy copy, IDictionary<Guid, ReviewScriptDetailResponse> scripts, string key, bool keepMine, string newKey)
    {
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(scripts);

        var change = copy.Changes.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal) && item.State == OfflineChangeStates.Conflict);

        if (change is null)
        {
            return false;
        }

        if (change.Theirs is { } theirs)
        {
            scripts[change.ScriptId] = theirs;
        }

        if (!keepMine)
        {
            copy.Changes.Remove(change);
            return true;
        }

        change.Key = newKey;
        change.ScriptRowVersion = change.Theirs?.RowVersion ?? change.ScriptRowVersion;
        change.State = OfflineChangeStates.Pending;
        change.Message = null;
        change.Theirs = null;
        return true;
    }

    /// <summary>Removes a refused change once the lecturer has read why.</summary>
    public static bool Dismiss(OfflineCopy copy, string key)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return copy.Changes.RemoveAll(item => string.Equals(item.Key, key, StringComparison.Ordinal) && item.State == OfflineChangeStates.Refused) > 0;
    }

    /// <summary>
    /// The server's script after an accepted change. AlreadyApplied (a resend the server had kept) brings no script, so the
    /// change is applied to the local copy and the version the server reported is taken.
    /// </summary>
    private static void Accept(IDictionary<Guid, ReviewScriptDetailResponse> scripts, OfflineChange change, OfflineChangeResultResponse result)
    {
        if (result.Script is { } server)
        {
            scripts[change.ScriptId] = server;
            return;
        }

        if (!scripts.TryGetValue(change.ScriptId, out var local))
        {
            return;
        }

        var folded = LocalReview.Apply(local, change).Script ?? local;
        scripts[change.ScriptId] = folded with
        {
            RowVersion = result.ScriptRowVersion ?? local.RowVersion
        };
    }
}
