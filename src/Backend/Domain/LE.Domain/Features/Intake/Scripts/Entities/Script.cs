using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Features.Intake.Scripts.Events;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>
/// Aggregate root of one uploaded script (one PDF per student): its source file, pages, matched student,
/// transcribed answers and exceptions. Processing runs under a durable lease and stops while a person must act.
/// The original stays quarantined (never matched or read) until a safety scan clears it.
/// </summary>
public class Script : IntakeEntity, IHasDomainEvents
{
    public const int FileNameMaxLength = 180;
    public const int RegistrationNumberMaxLength = 64;

    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<ScriptPage> _pages = [];
    private readonly List<TranscribedAnswer> _answers = [];
    private readonly List<IntakeException> _exceptions = [];

    [SetsRequiredMembers]
    protected Script()
    {
    }

    public Guid BatchId
    {
        get; private set;
    }
    public Guid? StudentId
    {
        get; private set;
    }
    public string? RegistrationNumber
    {
        get; private set;
    }

    /// <summary>The registration number typed at upload, if any; matching then skips the QR codes.</summary>
    public string? ClaimedRegistrationNumber
    {
        get; private set;
    }

    public MatchMethod? MatchMethod
    {
        get; private set;
    }

    /// <summary>Student uploads only: the roster student whose account uploaded the script. That account is the authority for matching.</summary>
    public Guid? SubmittedByStudentId
    {
        get; private set;
    }

    /// <summary>Student uploads only: uploaded after the window's deadline, within its grace period.</summary>
    public bool IsLate
    {
        get; private set;
    }
    public string FileName { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string Sha256 { get; private set; } = string.Empty;
    public long SizeBytes
    {
        get; private set;
    }
    public int PageCount
    {
        get; private set;
    }
    public ScriptStatus Status
    {
        get; private set;
    }
    public string? StatusDetail
    {
        get; private set;
    }
    public string UploadedBy { get; private set; } = string.Empty;
    public DateTimeOffset UploadedAt
    {
        get; private set;
    }
    public DateTimeOffset? ScannedAt
    {
        get; private set;
    }
    public string? ScanEngine
    {
        get; private set;
    }
    public DateTimeOffset? MatchedAt
    {
        get; private set;
    }
    public DateTimeOffset? ExtractedAt
    {
        get; private set;
    }
    public string? Extractor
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

    public IReadOnlyCollection<ScriptPage> Pages => _pages.AsReadOnly();
    public IReadOnlyCollection<TranscribedAnswer> Answers => _answers.AsReadOnly();
    public IReadOnlyCollection<IntakeException> Exceptions => _exceptions.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public IEnumerable<ScriptPage> OrderedPages => _pages.OrderBy(page => page.PageNumber);

    public IEnumerable<IntakeException> OpenExceptions => _exceptions.Where(item => item.IsOpen);

    public bool IsActive => Status is not (ScriptStatus.Excluded or ScriptStatus.Superseded);

    public static Script Create(
        Guid batchId,
        string fileName,
        string storageKey,
        string sha256,
        long sizeBytes,
        int pageCount,
        string? claimedRegistrationNumber,
        string uploadedBy,
        DateTimeOffset now)
    {
        if (batchId == Guid.Empty)
        {
            throw new IntakeRuleException("Choose a batch.");
        }

        if (sizeBytes <= 0 || pageCount <= 0)
        {
            throw new IntakeRuleException("The script is empty.");
        }

        return new Script
        {
            BatchId = batchId,
            FileName = IntakeText.Required(fileName, "File name", FileNameMaxLength),
            StorageKey = IntakeText.Required(storageKey, "Storage key", 400),
            Sha256 = IntakeText.Required(sha256, "Checksum", 64),
            SizeBytes = sizeBytes,
            PageCount = pageCount,
            ClaimedRegistrationNumber = IntakeText.Optional(claimedRegistrationNumber, "Registration number", RegistrationNumberMaxLength),
            UploadedBy = IntakeText.Required(uploadedBy, "Uploader", 128),
            UploadedAt = now,
            Status = ScriptStatus.Uploaded,
            NextAttemptAt = now
        };
    }

    /// <summary>A student's own upload to a submission window. It is matched to the uploading student's account.</summary>
    public static Script CreateStudentUpload(
        Guid batchId,
        string fileName,
        string storageKey,
        string sha256,
        long sizeBytes,
        int pageCount,
        Guid studentId,
        bool isLate,
        string uploadedBy,
        DateTimeOffset now)
    {
        if (studentId == Guid.Empty)
        {
            throw new IntakeRuleException("Choose a student.");
        }

        var script = Create(batchId, fileName, storageKey, sha256, sizeBytes, pageCount, null, uploadedBy, now);
        script.SubmittedByStudentId = studentId;
        script.IsLate = isLate;
        return script;
    }

    /// <summary>
    /// A later upload from the same student replaces this one. The file and its record stay for audit; the script
    /// is never processed further or graded.
    /// </summary>
    public void Supersede(string actorId, DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        foreach (var item in OpenExceptions.ToList())
        {
            item.Close(IntakeExceptionStatus.Dismissed, "Superseded", actorId, null, now);
        }

        Status = ScriptStatus.Superseded;
        StatusDetail = "Replaced by a later upload.";
        Release();
        NextAttemptAt = null;
    }

    /// <summary>Takes the processing lease when the script is due. Returns false when it is not due or another worker owns it.</summary>
    public bool TryBeginProcessing(Guid leaseId, DateTimeOffset now, TimeSpan lease, int maxAttempts)
    {
        var due = Status is ScriptStatus.Uploaded or ScriptStatus.Scanned or ScriptStatus.Matched
            && NextAttemptAt is { } next && next <= now
            && (LeaseUntil is null || LeaseUntil <= now)
            && Attempts < maxAttempts;

        if (!due)
        {
            return false;
        }

        LeaseId = leaseId;
        LeaseUntil = now.Add(lease);
        Attempts++;
        return true;
    }

    /// <summary>
    /// A due script whose attempts ran out without finishing (for example the host stopped mid-run) is queued for a
    /// person instead of being retried forever. Returns true when it changed.
    /// </summary>
    public bool FailExhausted(DateTimeOffset now, int maxAttempts)
    {
        var stuck = Status is ScriptStatus.Uploaded or ScriptStatus.Scanned or ScriptStatus.Matched
            && NextAttemptAt is { } next && next <= now
            && (LeaseUntil is null || LeaseUntil <= now)
            && Attempts >= maxAttempts;

        if (!stuck)
        {
            return false;
        }

        Release();
        Raise(IntakeExceptionKind.ExtractionFailed, "Processing did not finish after several attempts.", null, now);
        return true;
    }

    public bool Owns(Guid leaseId)
    {
        return LeaseId == leaseId;
    }

    public void RecordScanClean(Guid leaseId, string engine, DateTimeOffset now)
    {
        EnsureLease(leaseId, ScriptStatus.Uploaded);
        Status = ScriptStatus.Scanned;
        ScannedAt = now;
        ScanEngine = IntakeText.Clip(engine, 64);
        StatusDetail = null;

        if (SubmittedByStudentId is { } studentId)
        {
            RaiseDomainEvent(new StudentScriptAcceptedEvent(Id, BatchId, studentId, FileName, PageCount, Sha256, IsLate, UploadedAt, now));
        }
    }

    /// <summary>The scanner found unsafe or unscannable content. The script stays quarantined and is never read.</summary>
    public void RecordUnsafe(Guid leaseId, string detail, DateTimeOffset now)
    {
        EnsureLease(leaseId, ScriptStatus.Uploaded);
        Raise(IntakeExceptionKind.MalwareDetected, detail, null, now);
        Release();
    }

    public void RecordPages(Guid leaseId, IReadOnlyCollection<PageReading> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        EnsureLease(leaseId, ScriptStatus.Scanned);
        _pages.Clear();
        _pages.AddRange(pages.OrderBy(page => page.PageNumber).Select(page => new ScriptPage(Id, page)));
        PageCount = Math.Max(PageCount, pages.Count);
    }

    /// <summary>Ties the script to a student found by QR or by the registration number typed at upload.</summary>
    public void Match(Guid leaseId, Guid studentId, string registrationNumber, MatchMethod method, DateTimeOffset now)
    {
        EnsureLease(leaseId, ScriptStatus.Scanned);
        SetStudent(studentId, registrationNumber, method, now);
        Status = ScriptStatus.Matched;
        StatusDetail = null;
    }

    /// <summary>Records a student who could not be confirmed (duplicate or off the roster) and raises the problem.</summary>
    public void RecordProvisionalStudent(
        Guid leaseId,
        Guid studentId,
        string? registrationNumber,
        MatchMethod method,
        IntakeExceptionKind kind,
        string detail,
        DateTimeOffset now)
    {
        EnsureLease(leaseId, ScriptStatus.Scanned);
        StudentId = studentId;
        RegistrationNumber = IntakeText.Optional(registrationNumber, "Registration number", RegistrationNumberMaxLength);
        MatchMethod = method;
        Raise(kind, detail, null, now);
        Release();
    }

    /// <summary>Stops processing and queues the script for a person.</summary>
    public void RaiseProblem(Guid leaseId, IntakeExceptionKind kind, string detail, DateTimeOffset now)
    {
        if (!Owns(leaseId))
        {
            throw new IntakeRuleException("Another worker owns this script.");
        }

        Raise(kind, detail, null, now);
        Release();
    }

    public void RecordAnswers(Guid leaseId, string extractor, IReadOnlyCollection<AnswerReading> answers, decimal lowConfidenceThreshold, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(answers);
        EnsureLease(leaseId, ScriptStatus.Matched);
        _answers.Clear();
        _answers.AddRange(answers.Select(answer => new TranscribedAnswer(Id, answer, extractor)));
        Extractor = IntakeText.Clip(extractor, 64);
        ExtractedAt = now;
        Status = ScriptStatus.Extracted;
        StatusDetail = null; // A successful read clears any note left by an earlier failed attempt.
        RaiseDomainEvent(new AnswersTranscribedEvent(Id, BatchId, _answers.Count, Extractor, now));

        foreach (var answer in _answers.Where(answer => answer.Confidence < lowConfidenceThreshold))
        {
            _exceptions.Add(new IntakeException(Id, BatchId, IntakeExceptionKind.LowConfidence,
                $"Answer {answer.Label} was read with {answer.Confidence:P0} confidence.", answer.Id, now));
        }

        Release();
        Settle(now);
    }

    /// <summary>Releases the lease and retries later, or raises ExtractionFailed when no retry is left.</summary>
    public void Retry(Guid leaseId, DateTimeOffset now, DateTimeOffset? retryAt, string detail)
    {
        if (!Owns(leaseId))
        {
            return;
        }

        if (retryAt is null)
        {
            Raise(IntakeExceptionKind.ExtractionFailed, detail, null, now);
            Release();
            return;
        }

        StatusDetail = IntakeText.Clip(detail, 300);
        LeaseId = null;
        LeaseUntil = null;
        NextAttemptAt = retryAt;
    }

    /// <summary>A person names the student for a script that could not be matched automatically.</summary>
    public void AssignStudent(Guid exceptionId, Guid studentId, string registrationNumber, string actorId, string? note, DateTimeOffset now)
    {
        var exception = FindOpen(exceptionId);

        if (!exception.IsMatchProblem)
        {
            throw new IntakeRuleException("Only matching problems are resolved by choosing a student.");
        }

        foreach (var item in OpenExceptions.Where(item => item.IsMatchProblem).ToList())
        {
            item.Close(IntakeExceptionStatus.Resolved, "AssignStudent", actorId, item.Id == exceptionId ? note : null, now);
        }

        var changed = StudentId != studentId;
        SetStudent(studentId, registrationNumber, Enums.MatchMethod.Resolved, now);

        if (changed || ExtractedAt is null)
        {
            _answers.Clear();
            ExtractedAt = null;
            Attempts = 0;
            NextAttemptAt = now;
        }

        Settle(now);
    }

    /// <summary>A person accepts a low-confidence answer as read, or corrects it.</summary>
    public void VerifyAnswer(Guid exceptionId, string? correctedText, string actorId, string? note, DateTimeOffset now)
    {
        var exception = FindOpen(exceptionId);

        if (exception.Kind != IntakeExceptionKind.LowConfidence || exception.AnswerId is null)
        {
            throw new IntakeRuleException("Only low-confidence answers are accepted or corrected.");
        }

        var answer = _answers.FirstOrDefault(item => item.Id == exception.AnswerId)
            ?? throw new IntakeRuleException("The answer is no longer on this script.");

        answer.Verify(actorId, correctedText, now);
        exception.Close(IntakeExceptionStatus.Resolved, correctedText is null ? "Accept" : "Correct", actorId, note, now);
        Settle(now);
    }

    /// <summary>
    /// Dismisses an exception. A dismissed low-confidence answer is kept as read; any other dismissal excludes the
    /// script from grading.
    /// </summary>
    public void Dismiss(Guid exceptionId, string actorId, string? note, DateTimeOffset now)
    {
        var exception = FindOpen(exceptionId);

        if (exception.Kind == IntakeExceptionKind.LowConfidence)
        {
            _answers.FirstOrDefault(item => item.Id == exception.AnswerId)?.Verify(actorId, null, now);
            exception.Close(IntakeExceptionStatus.Dismissed, "Dismiss", actorId, note, now);
            Settle(now);
            return;
        }

        foreach (var item in OpenExceptions.ToList())
        {
            item.Close(IntakeExceptionStatus.Dismissed, "Exclude", actorId, item.Id == exceptionId ? note : null, now);
        }

        Status = ScriptStatus.Excluded;
        StatusDetail = "Excluded from grading.";
        Release();
        NextAttemptAt = null;
    }

    /// <summary>Runs matching and extraction again from the furthest safe stage. Unsafe originals are never reprocessed.</summary>
    public void Reprocess(string actorId, DateTimeOffset now)
    {
        if (_exceptions.Any(item => item.Kind == IntakeExceptionKind.MalwareDetected))
        {
            throw new IntakeRuleException("A script that failed the safety scan cannot be reprocessed.");
        }

        if (Status is ScriptStatus.Excluded)
        {
            throw new IntakeRuleException("An excluded script cannot be reprocessed.");
        }

        if (Status is ScriptStatus.Superseded)
        {
            throw new IntakeRuleException("A replaced script cannot be reprocessed.");
        }

        if (LeaseUntil is { } until && until > now)
        {
            throw new IntakeRuleException("The script is being processed. Try again shortly.");
        }

        foreach (var item in OpenExceptions.Where(item => item.Kind is IntakeExceptionKind.ExtractionFailed or IntakeExceptionKind.LowConfidence
            || (item.IsMatchProblem && !KeepsStudentOnReprocess)).ToList())
        {
            item.Close(IntakeExceptionStatus.Resolved, "Reprocess", actorId, null, now);
        }

        _answers.Clear();
        ExtractedAt = null;
        Extractor = null;

        if (!KeepsStudentOnReprocess)
        {
            StudentId = null;
            RegistrationNumber = null;
            MatchMethod = null;
            MatchedAt = null;
        }

        Attempts = 0;
        NextAttemptAt = now;
        StatusDetail = null;
        Release();
        Settle(now);
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private void SetStudent(Guid studentId, string registrationNumber, MatchMethod method, DateTimeOffset now)
    {
        if (studentId == Guid.Empty)
        {
            throw new IntakeRuleException("Choose a student.");
        }

        StudentId = studentId;
        RegistrationNumber = IntakeText.Required(registrationNumber, "Registration number", RegistrationNumberMaxLength);
        MatchMethod = method;
        MatchedAt = now;
        RaiseDomainEvent(new ScriptMatchedEvent(Id, BatchId, studentId, method.ToString(), now));
    }

    /// <summary>A person's choice, or the uploading student's account, is kept when the script is read again.</summary>
    private bool KeepsStudentOnReprocess => MatchMethod is Enums.MatchMethod.Resolved or Enums.MatchMethod.Account;

    /// <summary>Recomputes the status from open exceptions and progress.</summary>
    private void Settle(DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        if (OpenExceptions.Any())
        {
            Status = ScriptStatus.Exception;
            NextAttemptAt = null;
            return;
        }

        if (StudentId is not null && ExtractedAt is not null)
        {
            Status = ScriptStatus.Ready;
            NextAttemptAt = null;
            StatusDetail = null;
            return;
        }

        Status = StudentId is not null && MatchedAt is not null ? ScriptStatus.Matched
            : ScannedAt is not null ? ScriptStatus.Scanned
            : ScriptStatus.Uploaded;

        NextAttemptAt ??= now;
    }

    private void Raise(IntakeExceptionKind kind, string detail, Guid? answerId, DateTimeOffset now)
    {
        _exceptions.Add(new IntakeException(Id, BatchId, kind, detail, answerId, now));
        Status = ScriptStatus.Exception;
        StatusDetail = IntakeText.Clip(detail, 300);
        NextAttemptAt = null;
    }

    private IntakeException FindOpen(Guid exceptionId)
    {
        var exception = _exceptions.FirstOrDefault(item => item.Id == exceptionId)
            ?? throw new IntakeRuleException("Exception not found on this script.");

        if (!exception.IsOpen)
        {
            throw new IntakeRuleException("This exception is already closed.");
        }

        return exception;
    }

    private void EnsureLease(Guid leaseId, ScriptStatus expected)
    {
        if (!Owns(leaseId))
        {
            throw new IntakeRuleException("Another worker owns this script.");
        }

        if (Status != expected)
        {
            throw new IntakeRuleException($"The script is {Status}, not {expected}.");
        }
    }

    private void Release()
    {
        LeaseId = null;
        LeaseUntil = null;
    }
}
