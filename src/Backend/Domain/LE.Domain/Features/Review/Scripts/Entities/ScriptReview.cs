using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.Domain.Features.Review.Scripts.Events;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Review.Scripts.Entities;

/// <summary>
/// Aggregate root of the lecturer's marks for one script. A locked script (its batch is being moderated, final or
/// released) refuses every change. Every change raises <see cref="Revision"/>, so a save that only touches an answer
/// still checks the script's row version.
/// </summary>
public class ScriptReview : ReviewEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<AnswerReview> _answers = [];

    [SetsRequiredMembers]
    protected ScriptReview()
    {
    }

    public Guid BatchReviewId
    {
        get; private set;
    }
    public Guid ScriptId
    {
        get; private set;
    }
    public Guid StudentId
    {
        get; private set;
    }
    public string? RegistrationNumber
    {
        get; private set;
    }
    public int PageCount
    {
        get; private set;
    }

    /// <summary>The grade the suggestions came from; null when the script was never graded.</summary>
    public Guid? SourceGradeId
    {
        get; private set;
    }

    public int SchemeVersion
    {
        get; private set;
    }
    public ScriptReviewStatus Status
    {
        get; private set;
    }
    public string? ApprovedBy
    {
        get; private set;
    }
    public DateTimeOffset? ApprovedAt
    {
        get; private set;
    }

    /// <summary>A person changed or reopened this script, so grading never replaces its marks and bulk approval skips it.</summary>
    public bool IsTouched
    {
        get; private set;
    }

    /// <summary>Intake no longer has this script in the batch, so it is left out of counts, moderation and release.</summary>
    public bool IsExcluded
    {
        get; private set;
    }

    public bool IsLocked
    {
        get; private set;
    }
    public decimal TotalMarks
    {
        get; private set;
    }
    public decimal MaxMarks
    {
        get; private set;
    }
    public int FlagCount
    {
        get; private set;
    }
    public int UnsettledFlagCount
    {
        get; private set;
    }
    public int MissingCount
    {
        get; private set;
    }
    public int Revision
    {
        get; private set;
    }

    public IReadOnlyCollection<AnswerReview> Answers => _answers.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool IsApproved => Status == ScriptReviewStatus.Approved;

    /// <summary>Nothing about this script needs a person: no flags, no missing marks, not over its maximum and never touched.</summary>
    public bool IsClean => !IsLocked && !IsExcluded && !IsApproved && !IsTouched && SourceGradeId is not null
        && FlagCount == 0 && MissingCount == 0 && TotalMarks <= MaxMarks;

    public decimal Percent => MaxMarks > 0m ? TotalMarks / MaxMarks * 100m : 0m;

    private IEnumerable<AnswerReview> Current => _answers.Where(answer => !answer.IsDeleted);

    public static ScriptReview Create(Guid batchReviewId, ScriptReviewSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (batchReviewId == Guid.Empty || source.ScriptId == Guid.Empty || source.StudentId == Guid.Empty)
        {
            throw new ReviewRuleException("Only scripts matched to a student are reviewed.");
        }

        var review = new ScriptReview { BatchReviewId = batchReviewId, ScriptId = source.ScriptId };
        review.ApplyIdentity(source);
        review.ApplyMarks(source);
        return review;
    }

    /// <summary>
    /// Follows intake and grading: who the script belongs to and, while no person has touched or approved it, the newest
    /// grade. Returns whether anything changed.
    /// </summary>
    public bool Sync(ScriptReviewSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        EnsureUnlocked();

        var moved = IsExcluded || StudentId != source.StudentId || RegistrationNumber != source.RegistrationNumber || PageCount != source.PageCount;

        if (moved)
        {
            IsExcluded = false;
            ApplyIdentity(source);
        }

        var regraded = source.GradeId is not null && source.GradeId != SourceGradeId && !IsTouched && !IsApproved;

        if (regraded)
        {
            ApplyMarks(source);
        }

        if (moved || regraded)
        {
            Revision++;
        }

        return moved || regraded;
    }

    /// <summary>Leaves out a script intake no longer has in the batch. Returns whether anything changed.</summary>
    public bool Exclude()
    {
        EnsureUnlocked();

        if (IsExcluded)
        {
            return false;
        }

        IsExcluded = true;
        Revision++;
        return true;
    }

    /// <summary>Saves the lecturer's mark and comments for one answer. Without a mark the answer waits for one.</summary>
    public AnswerReview SaveAnswer(Guid answerReviewId, decimal? mark, string? reason, string? studentComment)
    {
        EnsureEditable();

        var answer = Current.FirstOrDefault(item => item.Id == answerReviewId)
            ?? throw new ReviewRuleException("This question is no longer part of the script.");

        answer.Save(mark, reason, studentComment);
        Touch();
        return answer;
    }

    public void Approve(string approvedBy, DateTimeOffset now)
    {
        EnsureEditable();

        if (UnsettledFlagCount > 0)
        {
            throw new ReviewRuleException("Settle every flagged answer before approving.");
        }

        if (MissingCount > 0)
        {
            throw new ReviewRuleException("Mark every answer before approving.");
        }

        if (!Current.Any())
        {
            throw new ReviewRuleException("This script has no answers to approve.");
        }

        if (TotalMarks > MaxMarks)
        {
            throw new ReviewRuleException($"The marks add up to more than the exam's {MaxMarks:0.##}.");
        }

        Status = ScriptReviewStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = now;
        Revision++;
        RaiseDomainEvent(new ScriptApprovedEvent(Id, BatchReviewId, ScriptId, StudentId, TotalMarks, MaxMarks, now));
    }

    /// <summary>Makes an approved script editable again. It counts as touched, so grading and bulk approval leave it alone.</summary>
    public void Reopen()
    {
        EnsureUnlocked();

        if (!IsApproved)
        {
            throw new ReviewRuleException("This script is not approved.");
        }

        ClearApproval();
        Touch();
    }

    /// <summary>Replaces the lecturer's marks with the newest grade and opens the script again.</summary>
    public void UseNewGrade(ScriptReviewSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        EnsureUnlocked();

        if (source.GradeId is null || source.GradeId == SourceGradeId)
        {
            throw new ReviewRuleException("There is no new grade for this script.");
        }

        ClearApproval();
        ApplyMarks(source);
        IsTouched = false;
        Revision++;
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    /// <summary>Takes the marks second marking settled on. This is the one change a locked script allows.</summary>
    internal void Settle(SecondMarking marking)
    {
        if (!IsLocked || !marking.IsSettled || marking.ScriptReviewId != Id)
        {
            throw new ReviewRuleException("These marks are not settled.");
        }

        foreach (var answer in Current)
        {
            var settled = marking.Marks.FirstOrDefault(mark => mark.AnswerReviewId == answer.Id)?.SettledMark
                ?? throw new ReviewRuleException("These marks are not settled.");

            answer.Settle(settled);
        }

        Recalculate();
        Revision++;
    }

    internal void Lock()
    {
        IsLocked = true;
        Revision++;
    }

    internal void Unlock()
    {
        IsLocked = false;
        Revision++;
    }

    private void ApplyIdentity(ScriptReviewSource source)
    {
        StudentId = source.StudentId;
        RegistrationNumber = source.RegistrationNumber;
        PageCount = source.PageCount;
    }

    private void ApplyMarks(ScriptReviewSource source)
    {
        SourceGradeId = source.GradeId;
        SchemeVersion = source.SchemeVersion;
        MaxMarks = ReviewText.Marks(Math.Max(0m, source.MaxMarks));

        // A target the new scheme dropped is kept as a deleted row; matching targets are updated in place.
        foreach (var dropped in Current.Where(answer => !source.Answers.Any(answer.IsFor)).ToList())
        {
            dropped.IsDeleted = true;
        }

        for (var index = 0; index < source.Answers.Count; index++)
        {
            var target = source.Answers[index];
            var existing = _answers.FirstOrDefault(answer => answer.IsFor(target));

            if (existing is null)
            {
                _answers.Add(new AnswerReview(Id, index, target));
            }
            else
            {
                existing.Reset(index, target);
            }
        }

        Recalculate();
    }

    private void ClearApproval()
    {
        Status = ScriptReviewStatus.Open;
        ApprovedBy = null;
        ApprovedAt = null;
    }

    private void Touch()
    {
        IsTouched = true;
        Recalculate();
        Revision++;
    }

    private void Recalculate()
    {
        TotalMarks = ReviewText.Marks(Current.Sum(answer => answer.FinalMark ?? 0m));
        FlagCount = Current.Count(answer => answer.IsFlagged);
        UnsettledFlagCount = Current.Count(answer => answer.IsFlagged && answer.Decision == AnswerDecision.Pending);
        MissingCount = Current.Count(answer => answer.FinalMark is null);
    }

    private void EnsureUnlocked()
    {
        if (IsLocked)
        {
            throw new ReviewRuleException("These marks are locked. The batch must be returned or reopened first.");
        }
    }

    private void EnsureEditable()
    {
        EnsureUnlocked();

        if (IsExcluded)
        {
            throw new ReviewRuleException("This script is no longer part of the batch.");
        }

        if (IsApproved)
        {
            throw new ReviewRuleException("Reopen the script before changing it.");
        }
    }
}
