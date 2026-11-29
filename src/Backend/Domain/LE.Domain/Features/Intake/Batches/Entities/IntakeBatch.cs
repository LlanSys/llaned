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

    /// <summary>Incremented on every change; shown to clients so they can tell when a batch moved on.</summary>
    public int Revision
    {
        get; private set;
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool AcceptsUploads => Status == IntakeBatchStatus.Open;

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

        if (!scripts.Any(status => status != ScriptStatus.Excluded))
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

        if (Status == IntakeBatchStatus.Open)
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
        var active = scripts.Where(status => status != ScriptStatus.Excluded).ToList();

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

    private void Touch()
    {
        Revision++;
    }
}
