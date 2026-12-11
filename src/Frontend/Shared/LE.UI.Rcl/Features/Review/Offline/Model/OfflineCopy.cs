using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// One batch on this device, as kept in the encrypted store: the copy's state, how to reach the server (workspace and
/// device token), the batch, which scripts and pages it holds and the changes made offline. The scripts themselves are
/// kept as separate records.
/// </summary>
public sealed class OfflineCopy
{
    public const string Active = "Active";
    public const string Expired = "Expired";
    public const string Returned = "Returned";
    public const string Revoked = "Revoked";

    public Guid CheckoutId
    {
        get; set;
    }

    public Guid BatchReviewId
    {
        get; set;
    }

    public Guid TenantId
    {
        get; set;
    }

    public Guid DeviceId
    {
        get; set;
    }

    public string DeviceToken { get; set; } = string.Empty;

    /// <summary>Active, Expired, Returned or Revoked, as the server last said.</summary>
    public string Status { get; set; } = Active;

    public DateTimeOffset ExpiresAt
    {
        get; set;
    }

    public DateTimeOffset? LastSyncAt
    {
        get; set;
    }

    /// <summary>Why the copy ended, in the server's words.</summary>
    public string? Reason
    {
        get; set;
    }

    public DateTimeOffset? DownloadedAt
    {
        get; set;
    }

    /// <summary>The batch as downloaded; null until the download finishes.</summary>
    public ReviewBatchDetailResponse? Batch
    {
        get; set;
    }

    public List<Guid> ScriptIds { get; set; } = [];

    public int PageCount
    {
        get; set;
    }

    /// <summary>Page images that did not download; the next sync tries again.</summary>
    public List<OfflinePage> MissingPages { get; set; } = [];

    /// <summary>Changes not yet accepted by the server, in the order they were made.</summary>
    public List<OfflineChange> Changes { get; set; } = [];

    public bool IsDownloaded => Batch is not null;

    /// <summary>Marks can change only on an active copy whose time is not up. An expired copy can still sync.</summary>
    public bool CanEdit(DateTimeOffset now)
    {
        return IsDownloaded && Status == Active && ExpiresAt > now;
    }

    /// <summary>What the lecturer sees: Active, Expired (locked, sync only) or Revoked (being wiped).</summary>
    public string State(DateTimeOffset now)
    {
        return Status switch
        {
            Active when ExpiresAt > now => Active,
            Active or Expired => Expired,
            _ => Revoked
        };
    }

    public int Count(string state)
    {
        return Changes.Count(change => change.State == state);
    }

    /// <summary>Takes the server's word on the copy: renewed expiry, or that it has ended.</summary>
    public void Apply(OfflineCheckoutStateResponse state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Status = state.Status;
        ExpiresAt = state.ExpiresAt;
        LastSyncAt = state.LastSyncAt ?? LastSyncAt;
        Reason = state.Reason;
    }
}
