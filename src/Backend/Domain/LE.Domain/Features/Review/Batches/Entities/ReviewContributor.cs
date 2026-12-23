using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>Someone who worked on a batch's marks, as first, second or third marker. Kept for good: they may never moderate it.</summary>
public class ReviewContributor : ReviewEntity
{
    public const int UserIdMaxLength = 128;

    [SetsRequiredMembers]
    protected ReviewContributor()
    {
    }

    [SetsRequiredMembers]
    internal ReviewContributor(Guid batchReviewId, string userId, bool isSecondMarkingOnly)
    {
        BatchReviewId = batchReviewId;
        UserId = userId;
        IsSecondMarkingOnly = isSecondMarkingOnly;
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public string UserId { get; private set; } = string.Empty;

    /// <summary>They only worked as second or third marker, so they have had no hand in the first marks.</summary>
    public bool IsSecondMarkingOnly
    {
        get; private set;
    }

    internal void MarkedFirst()
    {
        IsSecondMarkingOnly = false;
    }
}
