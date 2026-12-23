using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;

namespace LE.Domain.Features.Review.SecondMarkings.Entities;

/// <summary>One answer's first, second, proposed and settled marks. The first mark is a snapshot nothing changes.</summary>
public class SecondMark : ReviewEntity
{
    public const int LabelMaxLength = 40;
    public const int CommentMaxLength = 500;

    [SetsRequiredMembers]
    protected SecondMark()
    {
    }

    [SetsRequiredMembers]
    internal SecondMark(Guid secondMarkingId, Guid answerReviewId, string label, int order, decimal maxMarks, decimal firstMark)
    {
        SecondMarkingId = secondMarkingId;
        AnswerReviewId = answerReviewId;
        Label = label;
        AnswerOrder = order;
        MaxMarks = maxMarks;
        FirstMark = firstMark;
    }

    public Guid SecondMarkingId
    {
        get; private set;
    }
    public Guid AnswerReviewId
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
    public decimal FirstMark
    {
        get; private set;
    }
    public decimal? Mark
    {
        get; private set;
    }

    /// <summary>The second marker's note. Never shown to students.</summary>
    public string? Comment
    {
        get; private set;
    }

    public decimal? ProposedMark
    {
        get; private set;
    }
    public decimal? SettledMark
    {
        get; private set;
    }

    internal void Save(decimal? mark, string? comment)
    {
        Mark = mark is { } given ? Check(given) : null;
        Comment = ReviewText.Optional(comment, CommentMaxLength, "The comment");
    }

    internal void Propose(decimal mark)
    {
        ProposedMark = Check(mark);
    }

    internal void Settle(decimal mark)
    {
        SettledMark = Check(mark);
    }

    internal void Clear()
    {
        Mark = null;
        Comment = null;
    }

    private decimal Check(decimal mark)
    {
        var rounded = ReviewText.Marks(mark);
        return rounded >= 0m && rounded <= MaxMarks
            ? rounded
            : throw new ReviewRuleException($"The mark for question {Label} must be between 0 and {MaxMarks:0.##}.");
    }
}
