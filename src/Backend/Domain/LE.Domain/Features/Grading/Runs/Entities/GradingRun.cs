using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Grading.Common;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Runs.Events;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Grading.Runs.Entities;

/// <summary>
/// Aggregate root of one grading pass over an intake batch at a fixed scheme version. Scripts are graded as their own
/// aggregates; the run keeps the tally, the provider and model chosen when it was queued, and its lifecycle.
/// </summary>
public class GradingRun : GradingEntity, IHasDomainEvents
{
    public const int DetailMaxLength = 300;

    private readonly List<IDomainEvent> _domainEvents = [];

    [SetsRequiredMembers]
    protected GradingRun()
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
    public GradingTrigger Trigger
    {
        get; private set;
    }
    public string Provider { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public GradingRunStatus Status
    {
        get; private set;
    }
    public string? StatusDetail
    {
        get; private set;
    }
    public int TotalScripts
    {
        get; private set;
    }
    public int GradedScripts
    {
        get; private set;
    }
    public int ReviewScripts
    {
        get; private set;
    }
    public int FailedScripts
    {
        get; private set;
    }
    public long InputTokens
    {
        get; private set;
    }
    public long OutputTokens
    {
        get; private set;
    }
    public decimal EstimatedCostUsd
    {
        get; private set;
    }
    public string StartedBy { get; private set; } = string.Empty;
    public DateTimeOffset QueuedAt
    {
        get; private set;
    }
    public DateTimeOffset? StartedAt
    {
        get; private set;
    }
    public DateTimeOffset? CompletedAt
    {
        get; private set;
    }
    public string? CancelledBy
    {
        get; private set;
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>Queued or Running: the worker may grade its pending scripts.</summary>
    public bool IsActive => Status is GradingRunStatus.Queued or GradingRunStatus.Running;

    public bool IsFinished => Status is GradingRunStatus.Completed or GradingRunStatus.CompletedWithReview or GradingRunStatus.Failed
        or GradingRunStatus.Cancelled;

    public static GradingRun Create(
        Guid batchId,
        Guid examId,
        Guid courseOfferingId,
        int schemeVersion,
        GradingTrigger trigger,
        string provider,
        string model,
        int totalScripts,
        string startedBy,
        DateTimeOffset now)
    {
        if (batchId == Guid.Empty || examId == Guid.Empty || courseOfferingId == Guid.Empty)
        {
            throw new GradingRuleException("Choose a batch to grade.");
        }

        if (schemeVersion < 1)
        {
            throw new GradingRuleException("The batch has no marking scheme version.");
        }

        if (totalScripts < 1)
        {
            throw new GradingRuleException("The batch has no scripts ready for grading.");
        }

        if (!Enum.IsDefined(trigger))
        {
            throw new GradingRuleException("Choose a supported trigger.");
        }

        return new GradingRun
        {
            BatchId = batchId,
            ExamId = examId,
            CourseOfferingId = courseOfferingId,
            SchemeVersion = schemeVersion,
            Trigger = trigger,
            Provider = GradingText.Clip(provider, 32),
            Model = GradingText.Clip(model, 128),
            TotalScripts = totalScripts,
            StartedBy = GradingText.Clip(startedBy, 128),
            QueuedAt = now,
            Status = GradingRunStatus.Queued
        };
    }

    /// <summary>The worker started grading the run's scripts.</summary>
    public void Begin(DateTimeOffset now)
    {
        if (Status != GradingRunStatus.Queued)
        {
            return;
        }

        Status = GradingRunStatus.Running;
        StartedAt = now;
    }

    /// <summary>
    /// Takes the latest tally. An active run with nothing pending completes: Failed when every script failed,
    /// CompletedWithReview when any needs review or failed, otherwise Completed.
    /// </summary>
    public void Refresh(GradingRunTally tally, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(tally);
        TotalScripts = tally.Total;
        GradedScripts = tally.Graded;
        ReviewScripts = tally.NeedsReview;
        FailedScripts = tally.Failed;
        InputTokens = tally.InputTokens;
        OutputTokens = tally.OutputTokens;
        EstimatedCostUsd = Math.Round(tally.EstimatedCostUsd, 4);

        if (!IsActive || tally.Pending > 0 || tally.Total == 0)
        {
            return;
        }

        Status = tally.Failed == tally.Total ? GradingRunStatus.Failed
            : tally.NeedsReview > 0 || tally.Failed > 0 ? GradingRunStatus.CompletedWithReview
            : GradingRunStatus.Completed;

        StartedAt ??= now;
        CompletedAt = now;
        StatusDetail = null;
        RaiseDomainEvent(new GradingRunCompletedEvent(Id, BatchId, ExamId, SchemeVersion, tally.Graded, tally.NeedsReview, tally.Failed, now));
    }

    /// <summary>The cost guard stopped the run before it went over budget.</summary>
    public void Pause(string detail, DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        Status = GradingRunStatus.Paused;
        StatusDetail = GradingText.Clip(detail, DetailMaxLength);
        StartedAt ??= now;
    }

    public void Resume()
    {
        if (Status != GradingRunStatus.Paused)
        {
            throw new GradingRuleException("Only a paused run can be resumed.");
        }

        Status = GradingRunStatus.Running;
        StatusDetail = null;
    }

    public void Cancel(string actorId, DateTimeOffset now)
    {
        if (IsFinished)
        {
            throw new GradingRuleException("This run has already finished.");
        }

        Status = GradingRunStatus.Cancelled;
        CancelledBy = GradingText.Clip(actorId, 128);
        CompletedAt = now;
        StatusDetail = "Cancelled.";
    }

    /// <summary>A script in a finished run is graded again: the run is active until that grade lands.</summary>
    public void Reopen()
    {
        if (Status == GradingRunStatus.Cancelled)
        {
            throw new GradingRuleException("A cancelled run cannot grade again. Start a new run.");
        }

        if (Status is GradingRunStatus.Completed or GradingRunStatus.CompletedWithReview or GradingRunStatus.Failed)
        {
            Status = GradingRunStatus.Running;
            CompletedAt = null;
        }
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
