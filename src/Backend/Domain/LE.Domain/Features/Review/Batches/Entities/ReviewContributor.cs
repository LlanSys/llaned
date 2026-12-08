using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>Someone who edited, approved or submitted marks in a batch. Kept for good: they may never moderate it.</summary>
public class ReviewContributor : ReviewEntity
{
    public const int UserIdMaxLength = 128;

    [SetsRequiredMembers]
    protected ReviewContributor()
    {
    }

    [SetsRequiredMembers]
    internal ReviewContributor(Guid batchReviewId, string userId)
    {
        BatchReviewId = batchReviewId;
        UserId = userId;
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public string UserId { get; private set; } = string.Empty;
}
