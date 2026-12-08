using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>One script a moderator checks in one round of moderation, and their verdict.</summary>
public class ModerationSampleItem : ReviewEntity
{
    public const int CommentMaxLength = 1000;

    [SetsRequiredMembers]
    protected ModerationSampleItem()
    {
    }

    [SetsRequiredMembers]
    internal ModerationSampleItem(Guid batchReviewId, Guid scriptReviewId, int round, bool isAdded)
    {
        BatchReviewId = batchReviewId;
        ScriptReviewId = scriptReviewId;
        Round = round;
        IsAdded = isAdded;
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public Guid ScriptReviewId
    {
        get; private set;
    }
    public int Round
    {
        get; private set;
    }

    /// <summary>A moderator chose this script; it was not drawn.</summary>
    public bool IsAdded
    {
        get; private set;
    }

    public ModerationVerdict Verdict
    {
        get; private set;
    }
    public string? Comment
    {
        get; private set;
    }
    public string? DecidedBy
    {
        get; private set;
    }
    public DateTimeOffset? DecidedAt
    {
        get; private set;
    }

    internal void Decide(ModerationVerdict verdict, string? comment, string userId, DateTimeOffset now)
    {
        Verdict = verdict;
        Comment = comment;
        DecidedBy = userId;
        DecidedAt = now;
    }
}
