using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;

namespace LE.Domain.Features.Review.SecondMarkings.Entities;

/// <summary>
/// Aggregate root of one script's independent second marking. Close totals settle on the average; otherwise the two
/// markers agree marks, or a third marker decides. Both markers' own marks are kept, also after the script is marked again.
/// </summary>
public class SecondMarking : ReviewEntity
{
    public const int UserIdMaxLength = 128;
    public const int ReasonMaxLength = 900;
    private readonly List<SecondMark> _marks = [];

    [SetsRequiredMembers]
    protected SecondMarking()
    {
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public Guid ScriptReviewId
    {
        get; private set;
    }
    public SecondMarkingStatus Status
    {
        get; private set;
    }
    public SecondMarkingOutcome Outcome
    {
        get; private set;
    }

    /// <summary>The largest difference between the totals, as a percentage of the maximum, that settles on the average.</summary>
    public decimal TolerancePercent
    {
        get; private set;
    }

    public decimal MaxMarks
    {
        get; private set;
    }
    public decimal FirstTotal
    {
        get; private set;
    }
    public decimal? SecondTotal
    {
        get; private set;
    }
    public decimal? SettledTotal
    {
        get; private set;
    }

    /// <summary>Who did the second marking, once they finished.</summary>
    public string? MarkerId
    {
        get; private set;
    }

    public DateTimeOffset? FinishedAt
    {
        get; private set;
    }
    public MarkingSide? ProposedBy
    {
        get; private set;
    }

    /// <summary>Why the markers settled on these marks, or what the third marker should look at.</summary>
    public string? Reason
    {
        get; private set;
    }

    public string? SettledBy
    {
        get; private set;
    }
    public DateTimeOffset? SettledAt
    {
        get; private set;
    }

    /// <summary>The first marks changed afterwards or the batch was reopened, so this is history only.</summary>
    public bool IsSuperseded
    {
        get; private set;
    }

    public int Revision
    {
        get; private set;
    }

    public IReadOnlyCollection<SecondMark> Marks => _marks.AsReadOnly();

    public bool IsSettled => Status == SecondMarkingStatus.Settled;

    public static SecondMarking Create(ScriptReview script, decimal tolerancePercent)
    {
        ArgumentNullException.ThrowIfNull(script);

        if (!script.IsApproved)
        {
            throw new ReviewRuleException("Approve every script before submitting.");
        }

        var marking = new SecondMarking
        {
            BatchReviewId = script.BatchReviewId,
            ScriptReviewId = script.Id,
            TolerancePercent = tolerancePercent,
            MaxMarks = script.MaxMarks,
            FirstTotal = script.TotalMarks
        };

        foreach (var answer in script.Answers.Where(answer => !answer.IsDeleted).OrderBy(answer => answer.AnswerOrder))
        {
            marking._marks.Add(new SecondMark(marking.Id, answer.Id, answer.Label, answer.AnswerOrder, answer.MaxMarks, answer.FinalMark ?? 0m));
        }

        return marking;
    }

    /// <summary>Whether the script still has exactly the marks this settled on, so it need not be marked again.</summary>
    public bool Covers(ScriptReview script)
    {
        ArgumentNullException.ThrowIfNull(script);
        var answers = script.Answers.Where(answer => !answer.IsDeleted).ToList();
        return IsSettled && !IsSuperseded && script.Id == ScriptReviewId && script.MaxMarks == MaxMarks && answers.Count == _marks.Count
            && answers.All(answer => _marks.Any(mark => mark.AnswerReviewId == answer.Id && mark.SettledMark == answer.FinalMark));
    }

    public void SaveMark(Guid answerReviewId, decimal? mark, string? comment)
    {
        EnsureStatus(SecondMarkingStatus.Open, "The second marking of this script is finished.");

        var target = _marks.FirstOrDefault(item => item.AnswerReviewId == answerReviewId)
            ?? throw new ReviewRuleException("This question is not part of the script.");

        target.Save(mark, comment);
        Revision++;
    }

    /// <summary>Compares the two totals: close ones settle on the average, others wait for the markers to agree.</summary>
    public void Finish(string userId, DateTimeOffset now)
    {
        EnsureStatus(SecondMarkingStatus.Open, "The second marking of this script is finished.");

        if (_marks.Any(mark => mark.Mark is null))
        {
            throw new ReviewRuleException("Mark every answer before finishing.");
        }

        var total = _marks.Sum(mark => mark.Mark!.Value);
        EnsureTotal(total);
        SecondTotal = total;
        MarkerId = userId;
        FinishedAt = now;
        Revision++;

        if (Math.Abs(total - FirstTotal) <= TolerancePercent / 100m * MaxMarks)
        {
            SettleOnAverage();
            Complete(SecondMarkingOutcome.Averaged, userId, now);
        }
        else
        {
            Status = SecondMarkingStatus.Differs;
        }
    }

    /// <summary>One side suggests marks. It replaces any earlier suggestion and waits for the other side.</summary>
    public void Propose(MarkingSide side, IReadOnlyDictionary<Guid, decimal> marks, string? reason)
    {
        EnsureStatus(SecondMarkingStatus.Differs, "These marks are not waiting for the markers to agree.");
        var cleanReason = ReviewText.Required(reason, ReasonMaxLength, "The reason", "Say why these marks are right.");
        Apply(marks, (mark, value) => mark.Propose(value));
        ProposedBy = side;
        Reason = cleanReason;
        Revision++;
    }

    /// <summary>The other side accepts the suggested marks.</summary>
    public void Accept(MarkingSide side, string userId, DateTimeOffset now)
    {
        EnsureStatus(SecondMarkingStatus.Differs, "These marks are not waiting for the markers to agree.");

        if (ProposedBy is null)
        {
            throw new ReviewRuleException("Nobody has suggested marks yet.");
        }

        if (ProposedBy == side)
        {
            throw new ReviewRuleException("The other marker must accept these marks.");
        }

        foreach (var mark in _marks)
        {
            mark.Settle(mark.ProposedMark ?? throw new ReviewRuleException("Nobody has suggested marks yet."));
        }

        Complete(SecondMarkingOutcome.Agreed, userId, now);
    }

    public void SendToThirdMarker(string? reason)
    {
        EnsureStatus(SecondMarkingStatus.Differs, "These marks are not waiting for the markers to agree.");
        Reason = ReviewText.Required(reason, ReasonMaxLength, "The reason", "Say what you could not agree on.");
        Status = SecondMarkingStatus.WithThirdMarker;
        Revision++;
    }

    public void Decide(string userId, IReadOnlyDictionary<Guid, decimal> marks, string? reason, DateTimeOffset now)
    {
        EnsureStatus(SecondMarkingStatus.WithThirdMarker, "This script is not waiting for a third marker.");

        if (string.Equals(MarkerId, userId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ReviewSeparationException("You marked this script, so someone else must decide.");
        }

        var cleanReason = ReviewText.Required(reason, ReasonMaxLength, "The reason", "Say why these marks are right.");
        Apply(marks, (mark, value) => mark.Settle(value));
        Reason = cleanReason;
        Complete(SecondMarkingOutcome.ThirdMarker, userId, now);
    }

    /// <summary>Both totals and the settled one for the batch's history, which outlives this record being superseded.</summary>
    internal string Describe()
    {
        var totals = string.Create(CultureInfo.InvariantCulture, $"First {FirstTotal:0.##}, second {SecondTotal:0.##}, settled {SettledTotal:0.##}.");
        return Reason is null ? totals : $"{totals} {Reason}";
    }

    /// <summary>Empties unfinished marks, because another person takes over and must start from nothing.</summary>
    internal void StartOver()
    {
        EnsureStatus(SecondMarkingStatus.Open, "The second marking of this script is finished.");
        _marks.ForEach(mark => mark.Clear());
        Revision++;
    }

    internal void Supersede()
    {
        IsSuperseded = true;
        Revision++;
    }

    /// <summary>
    /// Rounds the running total rather than each answer, so the answers always add up to the rounded average and never
    /// to more than the exam's maximum.
    /// </summary>
    private void SettleOnAverage()
    {
        var exact = 0m;
        var rounded = 0m;

        foreach (var mark in _marks.OrderBy(mark => mark.AnswerOrder))
        {
            exact += (mark.FirstMark + mark.Mark!.Value) / 2m;
            var next = ReviewText.Marks(exact);
            mark.Settle(next - rounded);
            rounded = next;
        }
    }

    private void Apply(IReadOnlyDictionary<Guid, decimal> marks, Action<SecondMark, decimal> set)
    {
        ArgumentNullException.ThrowIfNull(marks);

        if (marks.Count != _marks.Count || _marks.Any(mark => !marks.ContainsKey(mark.AnswerReviewId)))
        {
            throw new ReviewRuleException("Give a mark for every answer.");
        }

        EnsureTotal(marks.Values.Sum(ReviewText.Marks));

        foreach (var mark in _marks)
        {
            set(mark, marks[mark.AnswerReviewId]);
        }
    }

    private void Complete(SecondMarkingOutcome outcome, string userId, DateTimeOffset now)
    {
        SettledTotal = _marks.Sum(mark => mark.SettledMark ?? 0m);
        Outcome = outcome;
        SettledBy = userId;
        SettledAt = now;
        Status = SecondMarkingStatus.Settled;
        Revision++;
    }

    private void EnsureTotal(decimal total)
    {
        if (total > MaxMarks)
        {
            throw new ReviewRuleException($"The marks add up to more than the exam's {MaxMarks:0.##}.");
        }
    }

    private void EnsureStatus(SecondMarkingStatus expected, string message)
    {
        if (IsSuperseded || Status != expected)
        {
            throw new ReviewRuleException(message);
        }
    }
}
