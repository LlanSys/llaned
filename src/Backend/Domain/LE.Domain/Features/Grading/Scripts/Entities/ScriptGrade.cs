using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Grading.Common;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.Domain.Features.Grading.Scripts.Events;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>
/// Aggregate root of one script's grade within a run: per-answer grades, totals, review state and the audit of how it
/// was produced. Grading runs under a durable lease. Only one grade per script and scheme version is current; older
/// grades stay as history.
/// </summary>
public class ScriptGrade : GradingEntity, IHasDomainEvents
{
    public const int DetailMaxLength = 300;

    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<AnswerGrade> _answers = [];

    [SetsRequiredMembers]
    protected ScriptGrade()
    {
    }

    public Guid RunId
    {
        get; private set;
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
    public int SchemeVersion
    {
        get; private set;
    }

    /// <summary>The script's page count when the grade was queued; used for cost estimates.</summary>
    public int PageCount
    {
        get; private set;
    }

    public ScriptGradeStatus Status
    {
        get; private set;
    }
    public string? StatusDetail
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
    public int ReviewCount
    {
        get; private set;
    }
    public bool IsCurrent
    {
        get; private set;
    }
    public DateTimeOffset? GradedAt
    {
        get; private set;
    }
    public string? Provider
    {
        get; private set;
    }
    public string? Model
    {
        get; private set;
    }
    public string? PromptVersion
    {
        get; private set;
    }
    public string? RequestId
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
    public long DurationMs
    {
        get; private set;
    }

    /// <summary>The model's raw JSON, gzip-compressed, kept for audit.</summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Mapped binary column.")]
    public byte[]? RawResponse
    {
        get; private set;
    }

    public Guid? LeaseId
    {
        get; private set;
    }
    public DateTimeOffset? LeaseUntil
    {
        get; private set;
    }
    public int Attempts
    {
        get; private set;
    }
    public DateTimeOffset? NextAttemptAt
    {
        get; private set;
    }

    public IReadOnlyCollection<AnswerGrade> Answers => _answers.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool IsPending => Status == ScriptGradeStatus.Pending;

    /// <summary>
    /// The script was read and marked, even when some answers need review. A refused or unusable reading, which leaves a
    /// whole-script detail, is not a success and is never charged to a client.
    /// </summary>
    public bool IsSuccessful => GradedAt is not null && StatusDetail is null;

    public static ScriptGrade Create(
        Guid runId,
        Guid batchId,
        Guid examId,
        Guid courseOfferingId,
        Guid scriptId,
        Guid studentId,
        string? registrationNumber,
        int schemeVersion,
        int pageCount,
        DateTimeOffset now)
    {
        if (runId == Guid.Empty || scriptId == Guid.Empty)
        {
            throw new GradingRuleException("Choose a script to grade.");
        }

        if (studentId == Guid.Empty)
        {
            throw new GradingRuleException("Only scripts matched to a student are graded.");
        }

        return new ScriptGrade
        {
            RunId = runId,
            BatchId = batchId,
            ExamId = examId,
            CourseOfferingId = courseOfferingId,
            ScriptId = scriptId,
            StudentId = studentId,
            RegistrationNumber = GradingText.ClipOptional(registrationNumber, 64),
            SchemeVersion = schemeVersion,
            PageCount = Math.Max(0, pageCount),
            Status = ScriptGradeStatus.Pending,
            NextAttemptAt = now
        };
    }

    /// <summary>Takes the grading lease when the grade is due. Returns false when it is not due or another worker owns it.</summary>
    public bool TryBeginGrading(Guid leaseId, DateTimeOffset now, TimeSpan lease, int maxAttempts)
    {
        if (!IsDue(now) || Attempts >= maxAttempts)
        {
            return false;
        }

        LeaseId = leaseId;
        LeaseUntil = now.Add(lease);
        Attempts++;
        return true;
    }

    /// <summary>A due grade whose attempts ran out without finishing fails instead of retrying forever.</summary>
    public bool FailExhausted(DateTimeOffset now, int maxAttempts)
    {
        if (!IsDue(now) || Attempts < maxAttempts)
        {
            return false;
        }

        Status = ScriptGradeStatus.Failed;
        StatusDetail = "Grading did not finish after several attempts.";
        NextAttemptAt = null;
        Release();
        return true;
    }

    public bool Owns(Guid leaseId)
    {
        return LeaseId == leaseId;
    }

    /// <summary>
    /// Records the per-answer grades. The grade needs review when any answer is flagged or a whole-script reason is
    /// given (for example a refusal). It becomes the script's current grade.
    /// </summary>
    public void RecordGrade(
        Guid leaseId,
        decimal maxMarks,
        IReadOnlyCollection<AnswerGradeDraft> answers,
        string? reviewReason,
        GradingAudit audit,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(audit);
        EnsureLease(leaseId);

        _answers.Clear();
        _answers.AddRange(answers.Select(answer => new AnswerGrade(Id, answer)));
        MaxMarks = GradingText.Marks(Math.Max(0m, maxMarks));
        TotalMarks = GradingText.Marks(Math.Min(MaxMarks, _answers.Sum(answer => answer.Score)));
        ReviewCount = _answers.Count(answer => answer.NeedsReview);
        var needsReview = ReviewCount > 0 || !string.IsNullOrWhiteSpace(reviewReason);
        Status = needsReview ? ScriptGradeStatus.NeedsReview : ScriptGradeStatus.Graded;
        StatusDetail = string.IsNullOrWhiteSpace(reviewReason) ? null : GradingText.Clip(reviewReason, DetailMaxLength);
        GradedAt = now;
        IsCurrent = true;
        ApplyAudit(audit);
        NextAttemptAt = null;
        Release();
        RaiseDomainEvent(new ScriptGradedEvent(Id, RunId, ScriptId, StudentId, SchemeVersion, TotalMarks, MaxMarks, needsReview, now));
    }

    /// <summary>A failure that retrying cannot fix (for example missing credentials). The script needs a person.</summary>
    public void Fail(Guid leaseId, string detail, GradingAudit? audit)
    {
        EnsureLease(leaseId);
        Status = ScriptGradeStatus.Failed;
        StatusDetail = GradingText.Clip(detail, DetailMaxLength);

        if (audit is not null)
        {
            ApplyAudit(audit);
        }

        NextAttemptAt = null;
        Release();
    }

    /// <summary>Releases the lease and retries later, or fails when no retry is left.</summary>
    public void Retry(Guid leaseId, DateTimeOffset? retryAt, string detail)
    {
        if (!Owns(leaseId))
        {
            return;
        }

        StatusDetail = GradingText.Clip(detail, DetailMaxLength);
        Release();

        if (retryAt is null)
        {
            Status = ScriptGradeStatus.Failed;
            NextAttemptAt = null;
            return;
        }

        NextAttemptAt = retryAt;
    }

    /// <summary>Gives the lease back without spending an attempt, for example when the cost guard pauses the run.</summary>
    public void Defer(Guid leaseId, DateTimeOffset retryAt, string detail)
    {
        if (!Owns(leaseId))
        {
            return;
        }

        Attempts = Math.Max(0, Attempts - 1);
        StatusDetail = GradingText.Clip(detail, DetailMaxLength);
        NextAttemptAt = retryAt;
        Release();
    }

    /// <summary>A newer grade replaced this one; it stays as history.</summary>
    public void Supersede()
    {
        IsCurrent = false;
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private bool IsDue(DateTimeOffset now)
    {
        return Status == ScriptGradeStatus.Pending
            && NextAttemptAt is { } next && next <= now
            && (LeaseUntil is null || LeaseUntil <= now);
    }

    private void ApplyAudit(GradingAudit audit)
    {
        Provider = GradingText.ClipOptional(audit.Provider, 32);
        Model = GradingText.ClipOptional(audit.Model, 128);
        PromptVersion = GradingText.ClipOptional(audit.PromptVersion, 64);
        RequestId = GradingText.ClipOptional(audit.RequestId, 128);
        InputTokens = Math.Max(0, audit.InputTokens);
        OutputTokens = Math.Max(0, audit.OutputTokens);
        EstimatedCostUsd = Math.Round(Math.Max(0m, audit.EstimatedCostUsd), 6);
        DurationMs = Math.Max(0, audit.DurationMs);
        RawResponse = audit.RawResponse;
    }

    private void EnsureLease(Guid leaseId)
    {
        if (!Owns(leaseId))
        {
            throw new GradingRuleException("Another worker owns this script grade.");
        }

        if (Status != ScriptGradeStatus.Pending)
        {
            throw new GradingRuleException($"The script grade is {Status}, not Pending.");
        }
    }

    private void Release()
    {
        LeaseId = null;
        LeaseUntil = null;
    }
}
