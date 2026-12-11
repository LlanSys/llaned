using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Offline.Entities;

/// <summary>
/// A change a device sent and the server applied, by its idempotency key, so a resend is answered as already applied.
/// It also remembers the script version the change was made on and the version it produced, so later changes the device
/// made on the same version still apply when nobody else changed the script in between.
/// </summary>
public class OfflineSyncReceipt : ReviewEntity
{
    public const int KeyMaxLength = 64;
    public const int VersionMaxLength = 64;

    [SetsRequiredMembers]
    protected OfflineSyncReceipt()
    {
    }

    public Guid CheckoutId
    {
        get; private set;
    }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid ScriptReviewId
    {
        get; private set;
    }

    /// <summary>The script version the device made the change on.</summary>
    public string SubmittedVersion { get; private set; } = string.Empty;

    /// <summary>The script version after the change; null until the change is saved.</summary>
    public string? ResultVersion
    {
        get; private set;
    }
    public DateTimeOffset AppliedAt
    {
        get; private set;
    }

    public static OfflineSyncReceipt Record(Guid checkoutId, string idempotencyKey, Guid scriptReviewId, string submittedVersion, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > KeyMaxLength)
        {
            throw new ReviewRuleException("Each change needs a key of up to 64 characters.");
        }

        if (string.IsNullOrWhiteSpace(submittedVersion) || submittedVersion.Length > VersionMaxLength)
        {
            throw new ReviewRuleException("Each change needs the script version it was made on.");
        }

        return new OfflineSyncReceipt
        {
            CheckoutId = checkoutId,
            IdempotencyKey = idempotencyKey,
            ScriptReviewId = scriptReviewId,
            SubmittedVersion = submittedVersion,
            AppliedAt = now
        };
    }

    public void Completed(string resultVersion)
    {
        ArgumentNullException.ThrowIfNull(resultVersion);
        ResultVersion = resultVersion.Length <= VersionMaxLength ? resultVersion : null;
    }
}
