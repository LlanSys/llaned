using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Batches.Events;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Batches.Entities;

/// <summary>
/// Aggregate root of one sitting's returned scripts. It stores identifiers only (exam, offering, term) and the
/// scheme version fixed from the published exam at creation. Scripts are their own aggregates; the batch status
/// is derived from them once uploads are closed.
/// </summary>
public class IntakeBatch : IntakeEntity, IHasDomainEvents
{
    public const int VenueMaxLength = 120;
    public const int MaxExpectedScripts = 5000;
    public const int MaxGraceMinutes = 120;

    private readonly List<IDomainEvent> _domainEvents = [];

    [SetsRequiredMembers]
    protected IntakeBatch()
    {
    }

    public Guid ExamId
    {
        get; private set;
    }
    public Guid CourseOfferingId
    {
        get; private set;
    }
    public Guid TermId
    {
        get; private set;
    }
    public int SchemeVersion
    {
        get; private set;
    }
    public PaperKind PaperKind
    {
        get; private set;
    }
    public string? Venue
    {
        get; private set;
    }
    public DateOnly SittingDate
    {
        get; private set;
    }
    public int ExpectedScriptCount
    {
        get; private set;
    }
    public string UploadedBy { get; private set; } = string.Empty;
    public IntakeBatchStatus Status
    {
        get; private set;
    }
    public DateTimeOffset? SubmittedAt
    {
        get; private set;
    }
    public string? SubmittedBy
    {
        get; private set;
    }
    public DateTimeOffset? ReadyAt
    {
        get; private set;
    }

    /// <summary>StaffUpload (the Phase 3 batch) or StudentSubmission (a window students upload to themselves).</summary>
    public IntakeBatchSource Source
    {
        get; private set;
    } = IntakeBatchSource.StaffUpload;

    /// <summary>Student windows only: uploads are accepted from here.</summary>
    public DateTimeOffset? OpensAt
    {
        get; private set;
    }

    /// <summary>Student windows only: uploads after this are flagged late.</summary>
    public DateTimeOffset? DueAt
    {
        get; private set;
    }

    /// <summary>Student windows only: minutes after the deadline in which late uploads are still accepted (0 to 120).</summary>
    public int GraceMinutes
    {
        get; private set;
    }

    /// <summary>Incremented on every change; shown to clients so they can tell when a batch moved on.</summary>
    public int Revision
    {
        get; private set;
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool AcceptsUploads => Status == IntakeBatchStatus.Open;

    public bool IsStudentWindow => Source == IntakeBatchSource.StudentSubmission;

    /// <summary>When a student window stops taking uploads: the deadline plus the grace period.</summary>
    public DateTimeOffset? ClosesAt => DueAt?.AddMinutes(GraceMinutes);

    /// <summary>
    /// Opens a student submission window. Students upload their own scripts from <paramref name="opensAt"/>;
    /// uploads after <paramref name="dueAt"/> are late, and none are taken once the grace period has passed.
    /// </summary>
    public static IntakeBatch CreateWindow(
        Guid examId,
        Guid courseOfferingId,
        Guid termId,
        int schemeVersion,
        PaperKind paperKind,
        int expectedScriptCount,
        DateTimeOffset opensAt,
        DateTimeOffset dueAt,
        int graceMinutes,
        string createdBy,
        DateTimeOffset now)
    {
        if (dueAt <= opensAt)
        {
            throw new IntakeRuleException("The deadline must be after the opening time.");
        }

        if (dueAt <= now)
        {
            throw new IntakeRuleException("The deadline must be in the future.");
        }

        var batch = Create(examId, courseOfferingId, termId, schemeVersion, paperKind, null, DateOnly.FromDateTime(dueAt.UtcDateTime),
            expectedScriptCount, createdBy);

        batch.Source = IntakeBatchSource.StudentSubmission;
        batch.OpensAt = opensAt;
        batch.DueAt = dueAt;
        batch.GraceMinutes = ValidGrace(graceMinutes);
        return batch;
    }

    /// <summary>
    /// Checks that a student may upload now and returns whether the upload is late (after the deadline, within the
    /// grace period).
    /// </summary>
    public bool EnsureAcceptsStudentUpload(DateTimeOffset now)
    {
        if (!IsStudentWindow)
        {
            throw new IntakeRuleException("This batch does not take student uploads.");
        }

        if (Status != IntakeBatchStatus.Open || now >= ClosesAt)
        {
            throw new IntakeRuleException("The deadline for this exam has passed. Uploads are closed.");
        }

        if (now < OpensAt)
        {
            throw new IntakeRuleException("This submission window is not open yet.");
        }

        return now > DueAt;
    }

    /// <summary>Whether a student may upload now (open, started and before the deadline plus grace).</summary>
    public bool AcceptsStudentUploadAt(DateTimeOffset now)
    {
        return IsStudentWindow && Status == IntakeBatchStatus.Open && now >= OpensAt && now < ClosesAt;
    }

    /// <summary>Whether the window is open and its deadline plus grace has passed, so it should close now.</summary>
    public bool IsDueToClose(DateTimeOffset now)
    {
        return IsStudentWindow && Status == IntakeBatchStatus.Open && now >= ClosesAt;
    }

    /// <summary>Moves the deadline (and grace period) of an open window. Uploads already taken keep their late flag.</summary>
    public void ExtendWindow(DateTimeOffset dueAt, int graceMinutes, DateTimeOffset now)
    {
        if (!IsStudentWindow)
        {
            throw new IntakeRuleException("Only a student submission window has a deadline.");
        }

        EnsureAcceptsUploads();

        if (dueAt <= now || dueAt <= OpensAt)
        {
            throw new IntakeRuleException("The new deadline must be in the future and after the opening time.");
        }

        DueAt = dueAt;
        GraceMinutes = ValidGrace(graceMinutes);
        SittingDate = DateOnly.FromDateTime(dueAt.UtcDateTime);
        Touch();
    }

    /// <summary>
    /// Closes a student window (at the deadline, or early when the lecturer grades now). With submissions it is
    /// submitted and follows its scripts to grading; with none it is Closed and never graded.
    /// </summary>
    public void CloseWindow(string actorId, IReadOnlyCollection<ScriptStatus> scripts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(scripts);

        if (!IsStudentWindow)
        {
            throw new IntakeRuleException("Only a student submission window can be closed this way.");
        }

        if (scripts.Any(IsActiveStatus))
        {
            Submit(actorId, scripts, now);
            return;
        }

        EnsureAcceptsUploads();
        Status = IntakeBatchStatus.Closed;
        SubmittedAt = now;
        SubmittedBy = IntakeText.Required(actorId, "Actor", 128);
        Touch();
    }

    /// <summary>Excluded and superseded scripts take no part in grading or in the batch's progress.</summary>
    public static bool IsActiveStatus(ScriptStatus status)
    {
        return status is not (ScriptStatus.Excluded or ScriptStatus.Superseded);
    }

    public static IntakeBatch Create(
        Guid examId,
        Guid courseOfferingId,
        Guid termId,
        int schemeVersion,
        PaperKind paperKind,
        string? venue,
        DateOnly sittingDate,
        int expectedScriptCount,
        string uploadedBy)
    {
        if (examId == Guid.Empty || courseOfferingId == Guid.Empty || termId == Guid.Empty)
        {
            throw new IntakeRuleException("Choose a published exam.");
        }

        if (schemeVersion < 1)
        {
            throw new IntakeRuleException("The exam has no active marking scheme.");
        }

        if (expectedScriptCount is < 1 or > MaxExpectedScripts)
        {
            throw new IntakeRuleException($"Expected scripts must be between 1 and {MaxExpectedScripts}.");
        }

        if (!Enum.IsDefined(paperKind))
        {
            throw new IntakeRuleException("Choose a supported paper kind.");
        }

        return new IntakeBatch
        {
            ExamId = examId,
            CourseOfferingId = courseOfferingId,
            TermId = termId,
            SchemeVersion = schemeVersion,
            PaperKind = paperKind,
            Venue = IntakeText.Optional(venue, "Venue", VenueMaxLength),
            SittingDate = sittingDate,
            ExpectedScriptCount = expectedScriptCount,
            UploadedBy = IntakeText.Required(uploadedBy, "Uploader", 128),
            Status = IntakeBatchStatus.Open,
            Revision = 1
        };
    }

    public void EnsureAcceptsUploads()
    {
        if (!AcceptsUploads)
        {
            throw new IntakeRuleException("Uploads are closed for this batch.");
        }
    }

    /// <summary>Closes uploads. The batch then follows its scripts: Processing until each is ready or needs a person.</summary>
    public void Submit(string actorId, IReadOnlyCollection<ScriptStatus> scripts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        EnsureAcceptsUploads();

        if (!scripts.Any(IsActiveStatus))
        {
            throw new IntakeRuleException("Upload at least one script before submitting the batch.");
        }

        Status = IntakeBatchStatus.Submitted;
        SubmittedAt = now;
        SubmittedBy = IntakeText.Required(actorId, "Actor", 128);
        Touch();
        Reevaluate(scripts, now);
    }

    /// <summary>Derives the batch status from its scripts once uploads are closed. Open batches keep their status.</summary>
    public void Reevaluate(IReadOnlyCollection<ScriptStatus> scripts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(scripts);

        if (Status is IntakeBatchStatus.Open or IntakeBatchStatus.Closed)
        {
            return;
        }

        var next = Derive(scripts);

        if (next == Status)
        {
            return;
        }

        Status = next;
        Touch();

        if (next == IntakeBatchStatus.ReadyForGrading)
        {
            ReadyAt = now;
            RaiseDomainEvent(new BatchReadyForGradingEvent(Id, ExamId, SchemeVersion, scripts.Count(status => status == ScriptStatus.Ready), now));
        }
        else
        {
            ReadyAt = null;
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

    internal static IntakeBatchStatus Derive(IReadOnlyCollection<ScriptStatus> scripts)
    {
        var active = scripts.Where(IsActiveStatus).ToList();

        if (active.Count > 0 && active.All(status => status == ScriptStatus.Ready))
        {
            return IntakeBatchStatus.ReadyForGrading;
        }

        var inFlight = active.Any(status => status is ScriptStatus.Uploaded or ScriptStatus.Scanned or ScriptStatus.Matched
            or ScriptStatus.Extracted);

        if (!inFlight && active.Any(status => status == ScriptStatus.Exception))
        {
            return IntakeBatchStatus.NeedsAttention;
        }

        return active.Count == 0 ? IntakeBatchStatus.NeedsAttention : IntakeBatchStatus.Processing;
    }

    private static int ValidGrace(int graceMinutes)
    {
        if (graceMinutes is < 0 or > MaxGraceMinutes)
        {
            throw new IntakeRuleException($"The grace period must be between 0 and {MaxGraceMinutes} minutes.");
        }

        return graceMinutes;
    }

    private void Touch()
    {
        Revision++;
    }
}
