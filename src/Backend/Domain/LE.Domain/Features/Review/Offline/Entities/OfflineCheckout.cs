using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Offline.Enums;

namespace LE.Domain.Features.Review.Offline.Entities;

/// <summary>
/// One batch review taken offline by one lecturer on one device. It is issued online with a one-time code that the
/// device exchanges within a minute; from then on only that device uses it. It lasts 14 days, and every sync while it is
/// active renews it. An expired copy may sync once and is then returned. A revoked or returned copy tells the device to
/// wipe it.
/// </summary>
public class OfflineCheckout : ReviewEntity
{
    public const int ReasonMaxLength = 500;
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromSeconds(60);

    [SetsRequiredMembers]
    protected OfflineCheckout()
    {
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public string UserId { get; private set; } = string.Empty;

    /// <summary>The device holding the copy; null until the one-time code is exchanged.</summary>
    public Guid? DeviceId
    {
        get; private set;
    }

    /// <summary>The label the lecturer gave the browser, used when the exchange registers a new device.</summary>
    public string DeviceLabel { get; private set; } = string.Empty;

    /// <summary>SHA-256 of the one-time code; cleared once the device has exchanged it.</summary>
    public string? CodeHash
    {
        get; private set;
    }
    public DateTimeOffset CodeExpiresAt
    {
        get; private set;
    }
    public DateTimeOffset IssuedAt
    {
        get; private set;
    }
    public DateTimeOffset ExpiresAt
    {
        get; private set;
    }
    public DateTimeOffset? LastSyncAt
    {
        get; private set;
    }
    public OfflineCheckoutStatus Status
    {
        get; private set;
    }

    /// <summary>Why the copy ended, in words the lecturer understands.</summary>
    public string? Reason
    {
        get; private set;
    }
    public DateTimeOffset? EndedAt
    {
        get; private set;
    }

    /// <summary>When the device was first told to wipe the copy.</summary>
    public DateTimeOffset? WipeSentAt
    {
        get; private set;
    }

    /// <summary>When the device confirmed it wiped the copy.</summary>
    public DateTimeOffset? WipedAt
    {
        get; private set;
    }

    public bool IsCollected => DeviceId is not null;

    /// <summary>The device may sync what it holds: the copy is active, or expired and not yet synced.</summary>
    public bool CanSync => Status is OfflineCheckoutStatus.Active or OfflineCheckoutStatus.Expired;

    /// <summary>The device should delete its copy.</summary>
    public bool MustWipe => Status is OfflineCheckoutStatus.Returned or OfflineCheckoutStatus.Revoked;

    public static OfflineCheckout Issue(Guid batchReviewId, string userId, string? deviceLabel, string codeHash, DateTimeOffset now)
    {
        if (batchReviewId == Guid.Empty)
        {
            throw new ReviewRuleException("Choose a batch to take offline.");
        }

        if (string.IsNullOrWhiteSpace(userId) || userId.Length > OfflineDevice.UserIdMaxLength)
        {
            throw new ReviewRuleException("Sign in again to take a batch offline.");
        }

        if (string.IsNullOrWhiteSpace(codeHash) || codeHash.Length != OfflineDevice.HashLength)
        {
            throw new ReviewRuleException("The offline code is not valid.");
        }

        return new OfflineCheckout
        {
            BatchReviewId = batchReviewId,
            UserId = userId,
            DeviceLabel = OfflineText.Label(deviceLabel),
            CodeHash = codeHash,
            CodeExpiresAt = now + CodeLifetime,
            IssuedAt = now,
            ExpiresAt = now + Lifetime,
            Status = OfflineCheckoutStatus.Active
        };
    }

    public bool BelongsTo(string userId)
    {
        return string.Equals(UserId, userId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether this copy stops the lecturer taking the same batch offline on another device.</summary>
    public bool HoldsBatch(DateTimeOffset now)
    {
        return Status == OfflineCheckoutStatus.Active && (IsCollected ? ExpiresAt > now : CodeExpiresAt > now);
    }

    /// <summary>Gives the copy to the device that presented the one-time code. The code works once, within a minute.</summary>
    public void Collect(Guid deviceId, string codeHash, DateTimeOffset now)
    {
        if (deviceId == Guid.Empty)
        {
            throw new ReviewRuleException("The device is not valid.");
        }

        if (Status != OfflineCheckoutStatus.Active || IsCollected || CodeHash is null
            || !string.Equals(CodeHash, codeHash, StringComparison.Ordinal) || now >= CodeExpiresAt)
        {
            throw new ReviewRuleException("This offline link has expired or was already used. Take the batch offline again.");
        }

        DeviceId = deviceId;
        CodeHash = null;
    }

    /// <summary>Whether the device presenting itself may use this copy.</summary>
    public bool IsOn(Guid deviceId)
    {
        return DeviceId is { } held && held == deviceId;
    }

    /// <summary>Marks an active copy whose time is up as expired. Returns whether anything changed.</summary>
    public bool CheckExpiry(DateTimeOffset now)
    {
        if (Status != OfflineCheckoutStatus.Active)
        {
            return false;
        }

        if (!IsCollected && now >= CodeExpiresAt)
        {
            End(OfflineCheckoutStatus.Revoked, "The offline copy was never opened on a device.", now);
            return true;
        }

        if (IsCollected && now >= ExpiresAt)
        {
            Status = OfflineCheckoutStatus.Expired;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Records a sync. An active copy is renewed for another <see cref="Lifetime"/> and true is returned; an expired
    /// copy has had its one sync and is returned.
    /// </summary>
    public bool RecordSync(DateTimeOffset now)
    {
        EnsureCanSync();
        LastSyncAt = now;

        if (Status == OfflineCheckoutStatus.Expired)
        {
            End(OfflineCheckoutStatus.Returned, "The offline copy expired and its last changes were synced.", now);
            return false;
        }

        ExpiresAt = now + Lifetime;
        return true;
    }

    /// <summary>The lecturer finished with the copy; the device removes it.</summary>
    public void Return(DateTimeOffset now)
    {
        EnsureCanSync();
        End(OfflineCheckoutStatus.Returned, "Returned from the device.", now);
    }

    /// <summary>Ends access. Changes the device has not synced are refused from now on.</summary>
    public void Revoke(string? reason, DateTimeOffset now)
    {
        if (!CanSync)
        {
            throw new ReviewRuleException("This offline copy has already ended.");
        }

        End(OfflineCheckoutStatus.Revoked, OfflineText.Clip(reason, ReasonMaxLength) ?? "Revoked.", now);
    }

    /// <summary>Notes that the device was told to wipe. Returns true the first time only.</summary>
    public bool RecordWipeSent(DateTimeOffset now)
    {
        if (!MustWipe || WipeSentAt is not null)
        {
            return false;
        }

        WipeSentAt = now;
        return true;
    }

    /// <summary>Notes that the device confirmed the wipe. Returns true the first time only.</summary>
    public bool RecordWiped(DateTimeOffset now)
    {
        if (!MustWipe || WipedAt is not null)
        {
            return false;
        }

        WipedAt = now;
        return true;
    }

    /// <summary>
    /// The device reported that it deleted everything it held, so the copy cannot sync again: a live copy ends as
    /// revoked, and the wipe counts as confirmed. Returns whether anything changed, so a repeated report does nothing.
    /// </summary>
    public bool RecordWipedOnDevice(string reason, DateTimeOffset now)
    {
        var changed = false;

        if (CanSync)
        {
            End(OfflineCheckoutStatus.Revoked, OfflineText.Clip(reason, ReasonMaxLength) ?? "Wiped on the device.", now);
            changed = true;
        }

        if (WipedAt is null)
        {
            WipedAt = now;
            changed = true;
        }

        return changed;
    }

    private void EnsureCanSync()
    {
        if (!CanSync)
        {
            throw new ReviewRuleException(Reason ?? "This offline copy has ended.");
        }
    }

    private void End(OfflineCheckoutStatus status, string reason, DateTimeOffset now)
    {
        Status = status;
        Reason = reason;
        EndedAt = now;
        CodeHash = null;
    }
}
