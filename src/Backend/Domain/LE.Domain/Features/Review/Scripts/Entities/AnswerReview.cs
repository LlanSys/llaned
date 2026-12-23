using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Enums;

namespace LE.Domain.Features.Review.Scripts.Entities;

/// <summary>The lecturer's decision on one answer. The suggested mark is a snapshot and never edited by people.</summary>
public class AnswerReview : ReviewEntity
{
    public const int LabelMaxLength = 40;
    public const int ReasonMaxLength = 500;
    public const int StudentCommentMaxLength = 1000;

    [SetsRequiredMembers]
    protected AnswerReview()
    {
    }

    [SetsRequiredMembers]
    internal AnswerReview(Guid scriptReviewId, int order, AnswerReviewSource source)
    {
        ScriptReviewId = scriptReviewId;
        QuestionId = source.QuestionId;
        PartId = source.PartId;
        Reset(order, source);
    }

    public Guid ScriptReviewId
    {
        get; private set;
    }
    public Guid QuestionId
    {
        get; private set;
    }
    public Guid? PartId
    {
        get; private set;
    }
    public string Label { get; private set; } = string.Empty;
    public int AnswerOrder
    {
        get; private set;
    }
    public decimal MaxMarks
    {
        get; private set;
    }
    public decimal? SuggestedMark
    {
        get; private set;
    }
    public bool IsFlagged
    {
        get; private set;
    }
    public decimal? FinalMark
    {
        get; private set;
    }
    public AnswerDecision Decision
    {
        get; private set;
    }

    /// <summary>Why the lecturer changed the suggestion. Never shown to students.</summary>
    public string? InternalReason
    {
        get; private set;
    }

    public string? StudentComment
    {
        get; private set;
    }

    internal bool IsFor(AnswerReviewSource source)
    {
        return !IsDeleted && QuestionId == source.QuestionId && PartId == source.PartId;
    }

    /// <summary>Takes a new suggestion. An unflagged suggestion stands unless the lecturer changes it; a flagged one waits for them.</summary>
    internal void Reset(int order, AnswerReviewSource source)
    {
        Label = source.Label.Length <= LabelMaxLength ? source.Label : source.Label[..LabelMaxLength];
        AnswerOrder = order;
        MaxMarks = ReviewText.Marks(Math.Max(0m, source.MaxMarks));
        SuggestedMark = source.SuggestedMark is { } mark ? ReviewText.Marks(Math.Clamp(mark, 0m, MaxMarks)) : null;
        IsFlagged = source.IsFlagged;
        FinalMark = IsFlagged ? null : SuggestedMark;
        Decision = FinalMark is null ? AnswerDecision.Pending : AnswerDecision.Accepted;
        InternalReason = null;
        StudentComment = null;
    }

    /// <summary>Takes the mark second marking settled on. The first marker's reason and comment stay.</summary>
    internal void Settle(decimal mark)
    {
        FinalMark = mark;
        Decision = mark == SuggestedMark ? AnswerDecision.Accepted : AnswerDecision.Overridden;
    }

    internal void Save(decimal? mark, string? reason, string? studentComment)
    {
        decimal? rounded = mark is { } given ? ReviewText.Marks(given) : null;

        if (rounded < 0m || rounded > MaxMarks)
        {
            throw new ReviewRuleException($"The mark for question {Label} must be between 0 and {MaxMarks:0.##}.");
        }

        var cleanReason = ReviewText.Optional(reason, ReasonMaxLength, "The reason");
        var cleanComment = ReviewText.Optional(studentComment, StudentCommentMaxLength, "The comment");

        if (rounded is not null && SuggestedMark is not null && rounded != SuggestedMark && cleanReason is null)
        {
            throw new ReviewRuleException($"Give a reason for changing the mark of question {Label}.");
        }

        FinalMark = rounded;
        Decision = rounded is null
            ? AnswerDecision.Pending
            : rounded == SuggestedMark ? AnswerDecision.Accepted : AnswerDecision.Overridden;

        InternalReason = cleanReason;
        StudentComment = cleanComment;
    }
}
