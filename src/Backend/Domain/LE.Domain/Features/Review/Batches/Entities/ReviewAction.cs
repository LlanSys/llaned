using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>One line of a batch review's history. Rows are only ever added.</summary>
public class ReviewAction : ReviewEntity
{
    public const int UserIdMaxLength = 128;
    public const int SubjectMaxLength = 120;
    public const int CommentMaxLength = 1000;

    [SetsRequiredMembers]
    protected ReviewAction()
    {
    }

    [SetsRequiredMembers]
    internal ReviewAction(Guid batchReviewId, ReviewActionKind kind, string userId, string? subject, string? comment, DateTimeOffset now)
    {
        BatchReviewId = batchReviewId;
        Kind = kind;
        UserId = userId;
        Subject = subject?.Length > SubjectMaxLength ? subject[..SubjectMaxLength] : subject;
        Comment = comment?.Length > CommentMaxLength ? comment[..CommentMaxLength] : comment;
        OccurredAt = now;
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public ReviewActionKind Kind
    {
        get; private set;
    }
    public string UserId { get; private set; } = string.Empty;

    /// <summary>What the action was about, for example a script's registration number.</summary>
    public string? Subject
    {
        get; private set;
    }

    public string? Comment
    {
        get; private set;
    }
    public DateTimeOffset OccurredAt
    {
        get; private set;
    }
}
