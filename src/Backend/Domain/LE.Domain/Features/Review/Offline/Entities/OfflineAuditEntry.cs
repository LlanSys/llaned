using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Offline.Enums;

namespace LE.Domain.Features.Review.Offline.Entities;

/// <summary>One fact about offline copies: a notice accepted, a download, a sync, a renewal, a revocation or a wipe. Only ever added.</summary>
public class OfflineAuditEntry : ReviewEntity
{
    public const int UserIdMaxLength = 128;
    public const int DetailMaxLength = 500;

    [SetsRequiredMembers]
    protected OfflineAuditEntry()
    {
    }

    public OfflineAuditKind Kind
    {
        get; private set;
    }

    /// <summary>The lecturer the copy belongs to.</summary>
    public string UserId { get; private set; } = string.Empty;

    /// <summary>Who did it: the lecturer, an administrator who revoked the copy, or the system.</summary>
    public string ActorId { get; private set; } = string.Empty;

    public Guid? CheckoutId
    {
        get; private set;
    }
    public Guid? DeviceId
    {
        get; private set;
    }
    public Guid? BatchReviewId
    {
        get; private set;
    }
    public int Applied
    {
        get; private set;
    }
    public int Conflicted
    {
        get; private set;
    }
    public int Refused
    {
        get; private set;
    }
    public string? Detail
    {
        get; private set;
    }
    public DateTimeOffset OccurredAt
    {
        get; private set;
    }

    public static OfflineAuditEntry NoticeAccepted(string userId, DateTimeOffset now)
    {
        return Create(OfflineAuditKind.NoticeAccepted, userId, userId, null, null, now);
    }

    /// <summary>A fact about one checkout, recorded by <paramref name="actorId"/>.</summary>
    public static OfflineAuditEntry For(OfflineAuditKind kind, OfflineCheckout checkout, string actorId, string? detail, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(checkout);
        return Create(kind, checkout.UserId, actorId, checkout, detail, now);
    }

    public static OfflineAuditEntry Synced(OfflineCheckout checkout, string actorId, int applied, int conflicted, int refused, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(checkout);
        var entry = Create(OfflineAuditKind.Synced, checkout.UserId, actorId, checkout, null, now);
        entry.Applied = Math.Max(0, applied);
        entry.Conflicted = Math.Max(0, conflicted);
        entry.Refused = Math.Max(0, refused);
        return entry;
    }

    private static OfflineAuditEntry Create(OfflineAuditKind kind, string userId, string actorId, OfflineCheckout? checkout, string? detail, DateTimeOffset now)
    {
        return new OfflineAuditEntry
        {
            Kind = kind,
            UserId = Clip(userId),
            ActorId = Clip(actorId),
            CheckoutId = checkout?.Id,
            DeviceId = checkout?.DeviceId,
            BatchReviewId = checkout?.BatchReviewId,
            Detail = OfflineText.Clip(detail, DetailMaxLength),
            OccurredAt = now
        };
    }

    private static string Clip(string value)
    {
        return value.Length <= UserIdMaxLength ? value : value[..UserIdMaxLength];
    }
}
