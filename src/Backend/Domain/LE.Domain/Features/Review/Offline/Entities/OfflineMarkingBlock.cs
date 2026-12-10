using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Offline.Entities;

/// <summary>A lecturer who may not take batches offline. Removing the block soft deletes it, so who blocked them stays on record.</summary>
public class OfflineMarkingBlock : ReviewEntity
{
    public const int UserIdMaxLength = 128;
    public const int ReasonMaxLength = 500;

    [SetsRequiredMembers]
    protected OfflineMarkingBlock()
    {
    }

    public string UserId { get; private set; } = string.Empty;
    public string BlockedBy { get; private set; } = string.Empty;
    public DateTimeOffset BlockedAt
    {
        get; private set;
    }
    public string? Reason
    {
        get; private set;
    }

    public static OfflineMarkingBlock Create(string userId, string blockedBy, string? reason, DateTimeOffset now)
    {
        var cleanUser = userId?.Trim();

        if (string.IsNullOrEmpty(cleanUser) || cleanUser.Length > UserIdMaxLength)
        {
            throw new ReviewRuleException("Choose the lecturer to block.");
        }

        return new OfflineMarkingBlock
        {
            UserId = cleanUser,
            BlockedBy = blockedBy,
            BlockedAt = now,
            Reason = ReviewText.Optional(reason, ReasonMaxLength, "The reason")
        };
    }
}
