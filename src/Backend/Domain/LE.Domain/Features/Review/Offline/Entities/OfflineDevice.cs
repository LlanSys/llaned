using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Offline.Entities;

/// <summary>
/// One lecturer's browser that holds offline copies. Only the SHA-256 hashes of its device token and its wipe report key
/// are kept, so neither can be read back from the database.
/// </summary>
public class OfflineDevice : ReviewEntity
{
    public const int UserIdMaxLength = 128;
    public const int LabelMaxLength = 120;
    public const int HashLength = 64;

    [SetsRequiredMembers]
    protected OfflineDevice()
    {
    }

    public string UserId { get; private set; } = string.Empty;
    public string Label { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the wipe report key. The browser keeps that key outside its encrypted store, so after five wrong PINs
    /// delete the store it can still tell the server the copies are gone. The key can do nothing else.
    /// </summary>
    public string? WipeKeyHash
    {
        get; private set;
    }

    public bool HasWipeKey => WipeKeyHash is not null;
    public DateTimeOffset RegisteredAt
    {
        get; private set;
    }
    public DateTimeOffset LastSeenAt
    {
        get; private set;
    }

    public static OfflineDevice Register(string userId, string? label, string tokenHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > UserIdMaxLength)
        {
            throw new ReviewRuleException("Sign in again to take a batch offline.");
        }

        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length != HashLength)
        {
            throw new ReviewRuleException("The device token is not valid.");
        }

        return new OfflineDevice
        {
            UserId = userId,
            Label = OfflineText.Label(label),
            TokenHash = tokenHash,
            RegisteredAt = now,
            LastSeenAt = now
        };
    }

    /// <summary>Gives the device its wipe report key. A device keeps the key it has.</summary>
    public void SetWipeKey(string wipeKeyHash)
    {
        if (string.IsNullOrWhiteSpace(wipeKeyHash) || wipeKeyHash.Length != HashLength)
        {
            throw new ReviewRuleException("The wipe report key is not valid.");
        }

        if (HasWipeKey)
        {
            throw new ReviewRuleException("This device already has a wipe report key.");
        }

        WipeKeyHash = wipeKeyHash;
    }

    public bool BelongsTo(string userId)
    {
        return string.Equals(UserId, userId, StringComparison.OrdinalIgnoreCase);
    }

    public void Seen(DateTimeOffset now)
    {
        if (now > LastSeenAt)
        {
            LastSeenAt = now;
        }
    }
}
