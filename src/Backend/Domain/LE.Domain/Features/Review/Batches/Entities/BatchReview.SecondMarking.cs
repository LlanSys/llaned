using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Batches.Services;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>
/// Second marking: who marks independently, which scripts, and how far apart two totals may be. The batch keeps the
/// second and third marker away from the first marks and moves to moderation once every script is settled.
/// </summary>
public partial class BatchReview
{
    public const decimal DefaultTolerancePercent = 5m;
    public const decimal MaxTolerancePercent = 50m;
    public const string NotFirstMarker = "You are a second or third marker for this exam, so you cannot change the first marks.";

    public SecondMarkingScope SecondMarkingScope
    {
        get; private set;
    }
    public decimal SecondMarkingTolerance { get; private set; } = DefaultTolerancePercent;
    public string? SecondMarkerId
    {
        get; private set;
    }
    public string? ThirdMarkerId
    {
        get; private set;
    }

    /// <summary>When second marking was last set up, so a new batch of the exam copies the newest choice.</summary>
    public DateTimeOffset? SecondMarkingPlannedAt
    {
        get; private set;
    }

    public bool IsSecondMarker(string userId)
    {
        return SecondMarkingScope != SecondMarkingScope.Off && string.Equals(SecondMarkerId, userId, StringComparison.OrdinalIgnoreCase);
    }

    public bool IsThirdMarker(string userId)
    {
        return SecondMarkingScope != SecondMarkingScope.Off && string.Equals(ThirdMarkerId, userId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Anyone who worked on the marks, or is named as second or third marker, may never moderate the batch.</summary>
    public bool IsBarredFromModerating(string userId)
    {
        return IsContributor(userId) || IsSecondMarker(userId) || IsThirdMarker(userId);
    }

    /// <summary>
    /// The second marker must not see the first marks or the suggestions before moderation, except on scripts whose
    /// second marking they have finished.
    /// </summary>
    public bool HidesMarksFrom(string userId)
    {
        return IsSecondMarker(userId) && (CanEditMarks || Status == BatchReviewStatus.InSecondMarking);
    }

    /// <summary>
    /// Sets up, changes or turns off second marking. Once it has started only the people can change; a new second marker
    /// starts unfinished scripts from nothing.
    /// </summary>
    public void PlanSecondMarking(
        string userId,
        SecondMarkingScope scope,
        decimal tolerancePercent,
        string? secondMarkerId,
        string? thirdMarkerId,
        IReadOnlyCollection<SecondMarking> markings,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(markings);

        if (!CanEditMarks && Status != BatchReviewStatus.InSecondMarking)
        {
            throw new ReviewRuleException("Second marking can only be changed before moderation.");
        }

        if (Status == BatchReviewStatus.InSecondMarking && (scope != SecondMarkingScope || tolerancePercent != SecondMarkingTolerance))
        {
            throw new ReviewRuleException("Second marking has started, so only the markers can be changed.");
        }

        var second = scope == SecondMarkingScope.Off ? null : Marker(secondMarkerId);
        var third = scope == SecondMarkingScope.Off ? null : Marker(thirdMarkerId);

        if (scope != SecondMarkingScope.Off)
        {
            EnsureIndependent(second, third, tolerancePercent);
        }

        if (second is not null && !string.Equals(second, SecondMarkerId, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var marking in markings.Where(marking => marking is { IsSuperseded: false, Status: SecondMarkingStatus.Open }))
            {
                marking.StartOver();
            }
        }

        SecondMarkingScope = scope;
        SecondMarkingTolerance = tolerancePercent;
        SecondMarkerId = second;
        ThirdMarkerId = third;
        SecondMarkingPlannedAt = now;
        Revision++;
        Log(ReviewActionKind.SecondMarkingPlanned, userId, scope switch
        {
            SecondMarkingScope.All => "Every script",
            SecondMarkingScope.Sample => "A sample",
            _ => "Turned off"
        }, null, now);
    }

    /// <summary>A new batch of an exam starts with the exam's second marking choice.</summary>
    public void CopySecondMarkingFrom(BatchReview other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.ExamId != ExamId)
        {
            throw new ReviewRuleException("The batches are for different exams.");
        }

        SecondMarkingScope = other.SecondMarkingScope;
        SecondMarkingTolerance = other.SecondMarkingTolerance;
        SecondMarkerId = other.SecondMarkerId;
        ThirdMarkerId = other.ThirdMarkerId;
        SecondMarkingPlannedAt = other.SecondMarkingPlannedAt;
    }

    public void EnsureSecondMarker(string userId)
    {
        EnsureInSecondMarking();

        if (!IsSecondMarker(userId))
        {
            throw new ReviewSeparationException("Only the second marker can mark this script now.");
        }
    }

    public void EnsureThirdMarker(string userId)
    {
        EnsureInSecondMarking();

        if (!IsThirdMarker(userId))
        {
            throw new ReviewSeparationException("Only the third marker can decide these marks.");
        }
    }

    /// <summary>
    /// Remembers who worked on a second marking as soon as they save, so replacing them later does not let them moderate.
    /// </summary>
    public void RecordSecondMarkSaved(string userId)
    {
        EnsureSecondMarker(userId);
        AddContributor(userId, isSecondMarkingOnly: true);
    }

    /// <summary>
    /// Which side a person speaks for on a script. A third marker, and a past or present second marker who did not mark
    /// it, has none.
    /// </summary>
    public MarkingSide? SideOf(string userId, SecondMarking marking)
    {
        ArgumentNullException.ThrowIfNull(marking);

        if (string.Equals(marking.MarkerId, userId, StringComparison.OrdinalIgnoreCase))
        {
            return MarkingSide.Second;
        }

        var isOnlySecondMarker = _contributors.Any(item => item.IsSecondMarkingOnly
            && string.Equals(item.UserId, userId, StringComparison.OrdinalIgnoreCase));

        return isOnlySecondMarker || IsSecondMarker(userId) || IsThirdMarker(userId) ? null : MarkingSide.First;
    }

    public MarkingSide EnsureSide(string userId, SecondMarking marking)
    {
        EnsureInSecondMarking();
        return SideOf(userId, marking) ?? throw new ReviewSeparationException("Only the two markers of this script can agree its marks.");
    }

    public void EnsureCanSendToThirdMarker(SecondMarking marking)
    {
        ArgumentNullException.ThrowIfNull(marking);

        if (ThirdMarkerId is null)
        {
            throw new ReviewRuleException("The lead lecturer must choose a third marker first.");
        }

        if (string.Equals(ThirdMarkerId, marking.MarkerId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ReviewRuleException("The third marker marked this script. The lead lecturer must choose someone else.");
        }
    }

    /// <summary>
    /// Records a step on one script's second marking. Settled marks replace the first ones, and when no script is left
    /// the batch goes to moderation. Raising the revision stops two people settling the last scripts unseen by each other.
    /// </summary>
    public void RecordSecondMarking(
        string userId,
        SecondMarking marking,
        IReadOnlyCollection<ScriptReview> scripts,
        IReadOnlyCollection<SecondMarking> markings,
        decimal passMarkPercent,
        Func<int, int> pick,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(marking);
        ArgumentNullException.ThrowIfNull(scripts);
        ArgumentNullException.ThrowIfNull(markings);
        EnsureInSecondMarking();
        EnsureOwn(scripts);
        AddContributor(userId, isSecondMarkingOnly: SideOf(userId, marking) != MarkingSide.First);
        Revision++;

        var script = scripts.FirstOrDefault(item => item.Id == marking.ScriptReviewId)
            ?? throw new ReviewRuleException("This script belongs to another batch.");

        if (!marking.IsSettled)
        {
            var kind = marking switch
            {
                { Status: SecondMarkingStatus.WithThirdMarker } => ReviewActionKind.SentToThirdMarker,
                { ProposedBy: not null } => ReviewActionKind.MarksProposed,
                _ => ReviewActionKind.SecondMarkingDiffers
            };

            Log(kind, userId, script.RegistrationNumber, marking.Reason, now);
            return;
        }

        script.Settle(marking);
        Log(ReviewActionKind.SecondMarkingSettled, userId, script.RegistrationNumber, marking.Describe(), now);

        if (markings.Where(item => !item.IsSuperseded).All(item => item.IsSettled))
        {
            SendToModeration(userId, scripts.Where(item => !item.IsExcluded).ToList(), passMarkPercent, pick, now);
        }
    }

    /// <summary>The scripts to second mark now: those chosen whose marks were not already settled as they stand.</summary>
    private IReadOnlyList<SecondMarking> NeededSecondMarkings(
        IReadOnlyCollection<ScriptReview> active,
        IReadOnlyCollection<SecondMarking> markings,
        decimal passMarkPercent,
        Func<int, int> pick)
    {
        if (SecondMarkingScope == SecondMarkingScope.Off)
        {
            return [];
        }

        EnsureIndependent(SecondMarkerId, ThirdMarkerId, SecondMarkingTolerance);
        var known = markings.Where(marking => !marking.IsSuperseded).ToDictionary(marking => marking.ScriptReviewId);
        var chosen = SecondMarkingScope == SecondMarkingScope.All
            ? active.Select(script => script.Id).ToHashSet()
            : ModerationSampler.Draw(active, known.Keys, passMarkPercent, pick).ToHashSet();

        var needed = new List<SecondMarking>();

        foreach (var script in active.Where(script => chosen.Contains(script.Id)))
        {
            if (known.TryGetValue(script.Id, out var earlier))
            {
                if (earlier.Covers(script))
                {
                    continue;
                }

                earlier.Supersede();
            }

            needed.Add(SecondMarking.Create(script, SecondMarkingTolerance));
        }

        return needed;
    }

    private void EnsureIndependent(string? second, string? third, decimal tolerancePercent)
    {
        if (tolerancePercent is < 0m or > MaxTolerancePercent)
        {
            throw new ReviewRuleException($"The allowed difference must be between 0% and {MaxTolerancePercent:0}%.");
        }

        if (second is null)
        {
            throw new ReviewRuleException("Choose a second marker.");
        }

        if (string.Equals(second, third, StringComparison.OrdinalIgnoreCase))
        {
            throw new ReviewRuleException("The second and third marker must be different people.");
        }

        if (MarkedFirst(second))
        {
            throw new ReviewRuleException("The second marker helped with the first marks of this exam. Choose someone else.");
        }

        if (third is not null && MarkedFirst(third))
        {
            throw new ReviewRuleException("The third marker helped with the first marks of this exam. Choose someone else.");
        }
    }

    /// <summary>Whether they worked on the first marks, so they can never be a second or third marker.</summary>
    public bool MarkedFirst(string userId)
    {
        return _contributors.Any(item => !item.IsSecondMarkingOnly && string.Equals(item.UserId, userId, StringComparison.OrdinalIgnoreCase));
    }

    private void EnsureFirstMarker(string userId)
    {
        if (IsSecondMarker(userId) || IsThirdMarker(userId))
        {
            throw new ReviewSeparationException(NotFirstMarker);
        }
    }

    private void EnsureInSecondMarking()
    {
        if (Status != BatchReviewStatus.InSecondMarking)
        {
            throw new ReviewRuleException("This batch is not in second marking.");
        }
    }

    private static string? Marker(string? userId)
    {
        var trimmed = userId?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
