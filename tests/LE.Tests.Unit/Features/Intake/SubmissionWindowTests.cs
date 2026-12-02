using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Batches.Events;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Features.Intake.Scripts.Events;

namespace LE.Tests.Unit.Features.Intake;

/// <summary>Student submission windows: when uploads are taken and flagged late, replacing uploads, and closing.</summary>
public sealed class SubmissionWindowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Closing = Now.AddHours(2);
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);

    [Fact]
    public void UploadsAreTakenFromOpeningUntilTheGracePeriodEndsAndFlaggedLateAfterTheDeadline()
    {
        var window = NewWindow(opensAt: Now.AddHours(1), dueAt: Now.AddHours(3), grace: 30);

        var early = Assert.Throws<IntakeRuleException>(() => window.EnsureAcceptsStudentUpload(Now));
        Assert.Contains("not open yet", early.Message, StringComparison.Ordinal);
        Assert.False(window.AcceptsStudentUploadAt(Now));

        Assert.False(window.EnsureAcceptsStudentUpload(Now.AddHours(1)));
        Assert.False(window.EnsureAcceptsStudentUpload(Now.AddHours(3)));
        Assert.True(window.EnsureAcceptsStudentUpload(Now.AddHours(3).AddMinutes(1)));
        Assert.True(window.EnsureAcceptsStudentUpload(Now.AddHours(3).AddMinutes(29)));
        Assert.True(window.AcceptsStudentUploadAt(Now.AddHours(3).AddMinutes(29)));

        var late = Assert.Throws<IntakeRuleException>(() => window.EnsureAcceptsStudentUpload(Now.AddHours(3).AddMinutes(30)));
        Assert.Contains("deadline", late.Message, StringComparison.Ordinal);
        Assert.False(window.IsDueToClose(Now.AddHours(3).AddMinutes(29)));
        Assert.True(window.IsDueToClose(Now.AddHours(3).AddMinutes(30)));
    }

    [Fact]
    public void WindowRulesAreEnforcedAndStaffBatchesAreUnchanged()
    {
        Assert.Throws<IntakeRuleException>(() => NewWindow(Now, Now, 0));
        Assert.Throws<IntakeRuleException>(() => NewWindow(Now.AddHours(-3), Now.AddHours(-1), 0));
        Assert.Throws<IntakeRuleException>(() => NewWindow(Now, Now.AddHours(1), IntakeBatch.MaxGraceMinutes + 1));

        var staff = IntakeBatch.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.Booklet, "Hall A",
            new DateOnly(2026, 12, 1), 10, "lead-1");

        Assert.Equal(IntakeBatchSource.StaffUpload, staff.Source);
        Assert.True(staff.AcceptsUploads);
        Assert.False(staff.IsDueToClose(Now.AddYears(1)));
        Assert.Throws<IntakeRuleException>(() => staff.EnsureAcceptsStudentUpload(Now));
        Assert.Throws<IntakeRuleException>(() => staff.ExtendWindow(Now.AddDays(1), 0, Now));
        Assert.Throws<IntakeRuleException>(() => staff.CloseWindow("lead-1", [], Now));
    }

    [Fact]
    public void LecturersExtendAnOpenWindow()
    {
        var window = NewWindow(Now.AddHours(-1), Now.AddHours(1), 0);
        var revision = window.Revision;

        window.ExtendWindow(Now.AddDays(2), 15, Now);
        Assert.Equal(Now.AddDays(2), window.DueAt);
        Assert.Equal(15, window.GraceMinutes);
        Assert.Equal(new DateOnly(2026, 12, 4), window.SittingDate);
        Assert.True(window.Revision > revision);
        Assert.Throws<IntakeRuleException>(() => window.ExtendWindow(Now.AddMinutes(-1), 0, Now));
    }

    [Fact]
    public void AnEmptyWindowClosesWithoutGradingAndAWindowWithUploadsFollowsItsScripts()
    {
        var empty = NewWindow(Now.AddHours(-2), Now.AddHours(1), 0);
        empty.CloseWindow("System", [ScriptStatus.Superseded, ScriptStatus.Excluded], Closing);
        Assert.Equal(IntakeBatchStatus.Closed, empty.Status);
        Assert.Empty(empty.DomainEvents);
        empty.Reevaluate([ScriptStatus.Ready], Closing);
        Assert.Equal(IntakeBatchStatus.Closed, empty.Status);
        Assert.Throws<IntakeRuleException>(() => empty.CloseWindow("System", [], Now));

        var window = NewWindow(Now.AddHours(-2), Now.AddHours(1), 0);
        window.CloseWindow("System", [ScriptStatus.Ready, ScriptStatus.Superseded], Closing);
        Assert.Equal(IntakeBatchStatus.ReadyForGrading, window.Status);
        Assert.Contains(window.DomainEvents, item => item is BatchReadyForGradingEvent { ReadyScripts: 1 });

        var processing = NewWindow(Now.AddHours(-2), Now.AddHours(1), 0);
        processing.CloseWindow("lead-1", [ScriptStatus.Uploaded], Closing);
        Assert.Equal(IntakeBatchStatus.Processing, processing.Status);
        Assert.Equal("lead-1", processing.SubmittedBy);
    }

    [Fact]
    public void AReplacedUploadLeavesProcessingAndGradingButKeepsItsRecord()
    {
        var studentId = Guid.CreateVersion7();
        var first = StudentScript(studentId, isLate: false);
        var lease = Guid.CreateVersion7();
        Assert.True(first.TryBeginProcessing(lease, Now, Lease, 5));
        first.RecordUnsafe(lease, "Unsafe.", Now);
        Assert.Single(first.OpenExceptions);

        first.Supersede("student-1", Now);
        Assert.Equal(ScriptStatus.Superseded, first.Status);
        Assert.False(first.IsActive);
        Assert.Empty(first.OpenExceptions);
        Assert.False(first.TryBeginProcessing(Guid.CreateVersion7(), Now.AddHours(1), Lease, 5));
        Assert.Throws<IntakeRuleException>(() => first.Reprocess("lead-1", Now));
        Assert.False(IntakeBatch.IsActiveStatus(ScriptStatus.Superseded));

        var batch = NewWindow(Now.AddHours(-2), Now.AddHours(1), 0);
        Assert.Throws<IntakeRuleException>(() => batch.Submit("lead-1", [ScriptStatus.Superseded], Now));
    }

    [Fact]
    public void AStudentUploadIsMatchedByAccountAndAReceiptEventFollowsTheCleanScan()
    {
        var studentId = Guid.CreateVersion7();
        var script = StudentScript(studentId, isLate: true);
        Assert.True(script.IsLate);
        Assert.Equal(studentId, script.SubmittedByStudentId);
        Assert.Null(script.ClaimedRegistrationNumber);

        var lease = Guid.CreateVersion7();
        Assert.True(script.TryBeginProcessing(lease, Now, Lease, 5));
        script.RecordScanClean(lease, "ClamAV", Now);
        var receipt = Assert.Single(script.DomainEvents.OfType<StudentScriptAcceptedEvent>());
        Assert.Equal(studentId, receipt.StudentId);
        Assert.True(receipt.IsLate);

        script.RecordPages(lease, []);
        script.Match(lease, studentId, "CSC/1", MatchMethod.Account, Now);
        script.RecordAnswers(lease, "Fake", [], 0.6m, Now);
        Assert.Equal(ScriptStatus.Ready, script.Status);

        // Reading again keeps the account's student, as it does for a person's choice.
        script.Reprocess("lead-1", Now);
        Assert.Equal(studentId, script.StudentId);
        Assert.Equal(MatchMethod.Account, script.MatchMethod);

        var staff = Script.Create(Guid.CreateVersion7(), "staff.pdf", "key", new string('B', 64), 100, 2, null, "lead-1", Now);
        var staffLease = Guid.CreateVersion7();
        Assert.True(staff.TryBeginProcessing(staffLease, Now, Lease, 5));
        staff.RecordScanClean(staffLease, "ClamAV", Now);
        Assert.Empty(staff.DomainEvents.OfType<StudentScriptAcceptedEvent>());
        Assert.Throws<IntakeRuleException>(() => Script.CreateStudentUpload(Guid.CreateVersion7(), "a.pdf", "key", new string('C', 64), 10, 1, Guid.Empty,
            false, "student-1", Now));
    }

    private static IntakeBatch NewWindow(DateTimeOffset opensAt, DateTimeOffset dueAt, int grace)
    {
        return IntakeBatch.CreateWindow(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.Booklet, 30, opensAt, dueAt, grace,
            "lead-1", Now);
    }

    private static Script StudentScript(Guid studentId, bool isLate)
    {
        return Script.CreateStudentUpload(Guid.CreateVersion7(), "answers.pdf", "key", new string('A', 64), 1024, 3, studentId, isLate, "student-1", Now);
    }
}
