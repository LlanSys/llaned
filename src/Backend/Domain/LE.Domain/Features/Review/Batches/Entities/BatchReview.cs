using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Batches.Events;
using LE.Domain.Features.Review.Batches.Services;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Review.Batches.Entities;

/// <summary>
/// Aggregate root of one graded batch's review: lecturers approve every script, a moderator who took no part checks a
/// sample, and the marks become final and are released. Contributors and history rows are only added, never removed.
/// </summary>
public partial class BatchReview : ReviewEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<ModerationSampleItem> _sample = [];
    private readonly List<ReviewContributor> _contributors = [];
    private readonly List<ReviewAction> _actions = [];

    [SetsRequiredMembers]
    protected BatchReview()
    {
    }

    public Guid BatchId
    {
        get; private set;
    }
    public Guid ExamId
    {
        get; private set;
    }
    public Guid CourseOfferingId
    {
        get; private set;
    }
    public int SchemeVersion
    {
        get; private set;
    }
    public BatchReviewStatus Status
    {
        get; private set;
    }

    /// <summary>How many times the batch was submitted for moderation.</summary>
    public int Round
    {
        get; private set;
    }

    public DateTimeOffset? SubmittedAt
    {
        get; private set;
    }
    public DateTimeOffset? FinalAt
    {
        get; private set;
    }
    public DateTimeOffset? ReleasedAt
    {
        get; private set;
    }

    /// <summary>The moderator's comment when they returned the batch.</summary>
    public string? ReturnComment
    {
        get; private set;
    }

    public int Revision
    {
        get; private set;
    }

    public IReadOnlyCollection<ModerationSampleItem> Sample => _sample.AsReadOnly();
    public IReadOnlyCollection<ReviewContributor> Contributors => _contributors.AsReadOnly();
    public IReadOnlyCollection<ReviewAction> Actions => _actions.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool CanEditMarks => Status is BatchReviewStatus.Reviewing or BatchReviewStatus.Returned;

    public IEnumerable<ModerationSampleItem> CurrentSample => _sample.Where(item => item.Round == Round);

    public static BatchReview Create(Guid batchId, Guid examId, Guid courseOfferingId, int schemeVersion)
    {
        if (batchId == Guid.Empty || examId == Guid.Empty || courseOfferingId == Guid.Empty)
        {
            throw new ReviewRuleException("Choose a graded batch to review.");
        }

        return new BatchReview
        {
            BatchId = batchId,
            ExamId = examId,
            CourseOfferingId = courseOfferingId,
            SchemeVersion = schemeVersion
        };
    }

    public bool IsContributor(string userId)
    {
        return _contributors.Any(item => string.Equals(item.UserId, userId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Scripts joined, left or were regraded. Raises the revision so this cannot cross with a submission unseen.</summary>
    public void RecordScriptsChanged(int schemeVersion)
    {
        EnsureCanEditMarks();
        SchemeVersion = schemeVersion;
        Revision++;
    }

    /// <summary>Remembers for good that this person worked on the marks, and writes it to the history.</summary>
    public void RecordMarking(string userId, ReviewActionKind kind, string? subject, string? comment, DateTimeOffset now)
    {
        EnsureCanEditMarks();
        EnsureFirstMarker(userId);
        AddContributor(userId);
        Log(kind, userId, subject, comment, now);
    }

    /// <summary>
    /// Locks every script and sends the batch to its second marker when some scripts need one, or to moderation.
    /// Returns the second markings to add. <paramref name="pick"/> returns a random index below its argument.
    /// </summary>
    public IReadOnlyList<SecondMarking> Submit(
        string userId,
        IReadOnlyCollection<ScriptReview> scripts,
        decimal passMarkPercent,
        Func<int, int> pick,
        DateTimeOffset now,
        IReadOnlyCollection<SecondMarking>? markings = null)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        EnsureCanEditMarks();
        EnsureFirstMarker(userId);
        EnsureOwn(scripts);

        var active = scripts.Where(script => !script.IsExcluded).ToList();

        if (active.Count == 0)
        {
            throw new ReviewRuleException("There are no scripts to submit.");
        }

        if (active.Any(script => !script.IsApproved))
        {
            throw new ReviewRuleException("Approve every script before submitting.");
        }

        var added = NeededSecondMarkings(active, markings ?? [], passMarkPercent, pick);

        foreach (var script in scripts)
        {
            script.Lock();
        }

        ReturnComment = null;
        AddContributor(userId);

        if (added.Count == 0)
        {
            SendToModeration(userId, active, passMarkPercent, pick, now);
        }
        else
        {
            MoveTo(BatchReviewStatus.InSecondMarking);
            Log(ReviewActionKind.SecondMarkingStarted, userId, added.Count == 1 ? "1 script" : $"{added.Count} scripts", null, now);
        }

        return added;
    }

    public void AddToSample(string userId, ScriptReview script, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(script);
        EnsureModerator(userId);
        EnsureOwn([script]);

        if (script.IsExcluded)
        {
            throw new ReviewRuleException("This script is no longer part of the batch.");
        }

        if (CurrentSample.Any(item => item.ScriptReviewId == script.Id))
        {
            throw new ReviewRuleException("This script is already in the sample.");
        }

        _sample.Add(new ModerationSampleItem(Id, script.Id, Round, isAdded: true));
        Revision++;
        Log(ReviewActionKind.SampleAdded, userId, script.RegistrationNumber, null, now);
    }

    public void RecordVerdict(string userId, ScriptReview script, ModerationVerdict verdict, string? comment, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(script);
        EnsureModerator(userId);

        var item = CurrentSample.FirstOrDefault(entry => entry.ScriptReviewId == script.Id)
            ?? throw new ReviewRuleException("This script is not in the sample.");

        if (verdict is not (ModerationVerdict.Agree or ModerationVerdict.Query))
        {
            throw new ReviewRuleException("Choose Agree or Query.");
        }

        var cleanComment = verdict == ModerationVerdict.Query
            ? ReviewText.Required(comment, ModerationSampleItem.CommentMaxLength, "The comment", "Say what you are querying.")
            : ReviewText.Optional(comment, ModerationSampleItem.CommentMaxLength, "The comment");

        item.Decide(verdict, cleanComment, userId, now);
        Revision++;
        Log(verdict == ModerationVerdict.Agree ? ReviewActionKind.Agreed : ReviewActionKind.Queried, userId, script.RegistrationNumber, cleanComment, now);
    }

    public void Accept(string userId, DateTimeOffset now)
    {
        EnsureModerator(userId);

        if (!CurrentSample.Any() || CurrentSample.Any(item => item.Verdict != ModerationVerdict.Agree))
        {
            throw new ReviewRuleException("Agree every script in the sample before accepting.");
        }

        FinalAt = now;
        MoveTo(BatchReviewStatus.Final);
        Log(ReviewActionKind.Accepted, userId, null, null, now);
        RaiseDomainEvent(new BatchModeratedEvent(Id, BatchId, ExamId, CourseOfferingId, now));
    }

    public void Return(string userId, string? comment, IReadOnlyCollection<ScriptReview> scripts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        EnsureModerator(userId);
        EnsureOwn(scripts);
        ReturnComment = ReviewText.Required(comment, ReviewAction.CommentMaxLength, "The comment", "Say why you are returning the batch.");
        Unlock(scripts);
        MoveTo(BatchReviewStatus.Returned);
        Log(ReviewActionKind.Returned, userId, null, ReturnComment, now);
    }

    public void Release(string userId, DateTimeOffset now)
    {
        if (Status != BatchReviewStatus.Final)
        {
            throw new ReviewRuleException("Only final marks can be released.");
        }

        ReleasedAt = now;
        MoveTo(BatchReviewStatus.Released);
        Log(ReviewActionKind.Released, userId, null, null, now);
        RaiseDomainEvent(new MarksReleasedEvent(Id, BatchId, ExamId, CourseOfferingId, now));
    }

    /// <summary>Puts a locked batch back to reviewing. Released marks are hidden from students at once.</summary>
    public void Reopen(
        string userId,
        string? reason,
        IReadOnlyCollection<ScriptReview> scripts,
        DateTimeOffset now,
        IReadOnlyCollection<SecondMarking>? markings = null)
    {
        ArgumentNullException.ThrowIfNull(scripts);

        if (CanEditMarks)
        {
            throw new ReviewRuleException("This batch is already open.");
        }

        EnsureOwn(scripts);
        var cleanReason = ReviewText.Required(reason, ReviewAction.CommentMaxLength, "The reason", "Say why you are reopening the batch.");
        Unlock(scripts);

        // Unfinished second marking starts again; settled scripts keep their marks and are only marked again if those change.
        foreach (var marking in (markings ?? []).Where(marking => !marking.IsSettled))
        {
            marking.Supersede();
        }

        FinalAt = null;
        ReleasedAt = null;
        MoveTo(BatchReviewStatus.Reviewing);
        Log(ReviewActionKind.Reopened, userId, null, cleanReason, now);
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private void SendToModeration(
        string userId,
        IReadOnlyCollection<ScriptReview> active,
        decimal passMarkPercent,
        Func<int, int> pick,
        DateTimeOffset now)
    {
        var queried = CurrentSample.Where(item => item.Verdict == ModerationVerdict.Query).Select(item => item.ScriptReviewId).ToList();
        var drawn = ModerationSampler.Draw(active, queried, passMarkPercent, pick);
        Round++;
        _sample.AddRange(drawn.Select(scriptId => new ModerationSampleItem(Id, scriptId, Round, isAdded: false)));
        SubmittedAt = now;
        MoveTo(BatchReviewStatus.InModeration);
        Log(ReviewActionKind.Submitted, userId, null, null, now);
    }

    private static void Unlock(IReadOnlyCollection<ScriptReview> scripts)
    {
        foreach (var script in scripts)
        {
            script.Unlock();
        }
    }

    private void MoveTo(BatchReviewStatus status)
    {
        Status = status;
        Revision++;
    }

    private void AddContributor(string userId, bool isSecondMarkingOnly = false)
    {
        var known = _contributors.FirstOrDefault(item => string.Equals(item.UserId, userId, StringComparison.OrdinalIgnoreCase));

        if (known is null)
        {
            _contributors.Add(new ReviewContributor(Id, userId, isSecondMarkingOnly));
        }
        else if (!isSecondMarkingOnly)
        {
            known.MarkedFirst();
        }
    }

    private void Log(ReviewActionKind kind, string userId, string? subject, string? comment, DateTimeOffset now)
    {
        _actions.Add(new ReviewAction(Id, kind, userId, subject, comment, now));
    }

    private void EnsureCanEditMarks()
    {
        if (!CanEditMarks)
        {
            throw new ReviewRuleException("These marks are locked. The batch must be returned or reopened first.");
        }
    }

    private void EnsureModerator(string userId)
    {
        if (Status != BatchReviewStatus.InModeration)
        {
            throw new ReviewRuleException("This batch is not waiting for moderation.");
        }

        if (IsBarredFromModerating(userId))
        {
            throw new ReviewSeparationException();
        }
    }

    private void EnsureOwn(IReadOnlyCollection<ScriptReview> scripts)
    {
        if (scripts.Any(script => script.BatchReviewId != Id))
        {
            throw new ReviewRuleException("This script belongs to another batch.");
        }
    }
}
