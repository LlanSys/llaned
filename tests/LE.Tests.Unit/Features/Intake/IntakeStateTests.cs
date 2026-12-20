using LE.Application.Features.Intake.Common;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Batches.Events;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;

namespace LE.Tests.Unit.Features.Intake;

public sealed class IntakeStateTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);

    [Fact]
    public void BatchesFollowTheirScriptsOnceUploadsClose()
    {
        var batch = NewBatch();
        Assert.True(batch.AcceptsUploads);
        Assert.Throws<IntakeRuleException>(() => batch.Submit("lead-1", [], Now));

        batch.Reevaluate([ScriptStatus.Ready], Now);
        Assert.Equal(IntakeBatchStatus.Open, batch.Status);

        batch.Submit("lead-1", [ScriptStatus.Uploaded, ScriptStatus.Ready], Now);
        Assert.Equal(IntakeBatchStatus.Processing, batch.Status);
        Assert.False(batch.AcceptsUploads);
        Assert.Throws<IntakeRuleException>(batch.EnsureAcceptsUploads);

        batch.Reevaluate([ScriptStatus.Exception, ScriptStatus.Ready], Now);
        Assert.Equal(IntakeBatchStatus.NeedsAttention, batch.Status);

        batch.Reevaluate([ScriptStatus.Excluded, ScriptStatus.Ready], Now);
        Assert.Equal(IntakeBatchStatus.ReadyForGrading, batch.Status);
        Assert.Contains(batch.DomainEvents, item => item is BatchReadyForGradingEvent { ReadyScripts: 1 });
    }

    [Fact]
    public void ManifestRulesAreEnforced()
    {
        Assert.Throws<IntakeRuleException>(() => IntakeBatch.Create(Guid.Empty, Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.Booklet,
            null, new DateOnly(2026, 12, 1), 10, "lead-1"));

        Assert.Throws<IntakeRuleException>(() => IntakeBatch.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 0,
            PaperKind.Booklet, null, new DateOnly(2026, 12, 1), 10, "lead-1"));

        Assert.Throws<IntakeRuleException>(() => IntakeBatch.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1,
            PaperKind.Booklet, null, new DateOnly(2026, 12, 1), 0, "lead-1"));
    }

    [Fact]
    public void ScriptsRunScanMatchAndExtractUnderALease()
    {
        var script = NewScript();
        var lease = Guid.CreateVersion7();

        Assert.True(script.TryBeginProcessing(lease, Now, Lease, 5));
        Assert.False(script.TryBeginProcessing(Guid.CreateVersion7(), Now, Lease, 5));
        Assert.Throws<IntakeRuleException>(() => script.Match(lease, Guid.CreateVersion7(), "CSC/1", MatchMethod.Qr, Now));

        script.RecordScanClean(lease, "ClamAV", Now);
        script.RecordPages(lease, [new PageReading(1, true, null, 1, null)]);
        script.Match(lease, Guid.CreateVersion7(), "CSC/1", MatchMethod.Qr, Now);
        script.RecordAnswers(lease, "Fake", [Reading("1", 0.9m), Reading("2", 0.95m)], 0.6m, Now);

        Assert.Equal(ScriptStatus.Ready, script.Status);
        Assert.Null(script.LeaseId);
        Assert.Empty(script.OpenExceptions);
    }

    [Fact]
    public void LowConfidenceAnswersWaitForAPerson()
    {
        var script = MatchedScript(out var lease);
        script.RecordAnswers(lease, "IronOcr", [Reading("1", 0.3m), Reading("2", 0.95m)], 0.6m, Now);

        Assert.Equal(ScriptStatus.Exception, script.Status);
        var exception = Assert.Single(script.OpenExceptions);
        Assert.Equal(IntakeExceptionKind.LowConfidence, exception.Kind);

        script.VerifyAnswer(exception.Id, "Corrected text", "lead-1", "Checked against the page.", Now);

        Assert.Equal(ScriptStatus.Ready, script.Status);
        var answer = script.Answers.Single(item => item.Label == "1");
        Assert.True(answer.IsVerified);
        Assert.True(answer.IsCorrected);
        Assert.Equal("Corrected text", answer.Text);
    }

    [Fact]
    public void UnsafeScriptsStayQuarantinedAndCannotBeReprocessed()
    {
        var script = NewScript();
        var lease = Guid.CreateVersion7();
        script.TryBeginProcessing(lease, Now, Lease, 5);
        script.RecordUnsafe(lease, "Failed the safety scan.", Now);

        Assert.Equal(ScriptStatus.Exception, script.Status);
        Assert.Equal(IntakeExceptionKind.MalwareDetected, Assert.Single(script.OpenExceptions).Kind);
        Assert.Throws<IntakeRuleException>(() => script.Reprocess("lead-1", Now));
        Assert.False(script.TryBeginProcessing(Guid.CreateVersion7(), Now.AddHours(1), Lease, 5));
    }

    [Fact]
    public void AssigningAStudentResolvesMatchingProblemsAndQueuesExtraction()
    {
        var script = NewScript();
        var lease = Guid.CreateVersion7();
        script.TryBeginProcessing(lease, Now, Lease, 5);
        script.RecordScanClean(lease, "ClamAV", Now);
        script.RaiseProblem(lease, IntakeExceptionKind.UnreadableQr, "No QR.", Now);
        var exception = Assert.Single(script.OpenExceptions);

        Assert.Throws<IntakeRuleException>(() => script.VerifyAnswer(exception.Id, null, "lead-1", null, Now));
        script.AssignStudent(exception.Id, Guid.CreateVersion7(), "CSC/9", "lead-1", null, Now);

        Assert.Equal(ScriptStatus.Matched, script.Status);
        Assert.Equal(MatchMethod.Resolved, script.MatchMethod);
        Assert.True(script.TryBeginProcessing(Guid.CreateVersion7(), Now, Lease, 5));
    }

    [Fact]
    public void DismissingAMatchingProblemExcludesTheScript()
    {
        var script = NewScript();
        var lease = Guid.CreateVersion7();
        script.TryBeginProcessing(lease, Now, Lease, 5);
        script.RecordScanClean(lease, "ClamAV", Now);
        script.RaiseProblem(lease, IntakeExceptionKind.QrMismatch, "Mixed students.", Now);

        script.Dismiss(script.OpenExceptions.Single().Id, "lead-1", "Wrong exam.", Now);

        Assert.Equal(ScriptStatus.Excluded, script.Status);
        Assert.Throws<IntakeRuleException>(() => script.Reprocess("lead-1", Now));
    }

    [Fact]
    public void RetriesBackOffThenQueueExtractionFailed()
    {
        var script = NewScript();
        var lease = Guid.CreateVersion7();
        script.TryBeginProcessing(lease, Now, Lease, 2);
        script.Retry(lease, Now, Now.AddSeconds(30), "Scanner unavailable.");
        Assert.Equal(ScriptStatus.Uploaded, script.Status);
        Assert.False(script.TryBeginProcessing(Guid.CreateVersion7(), Now, Lease, 2));

        var second = Guid.CreateVersion7();
        Assert.True(script.TryBeginProcessing(second, Now.AddSeconds(31), Lease, 2));
        script.Retry(second, Now.AddSeconds(31), null, "Scanner unavailable.");

        Assert.Equal(ScriptStatus.Exception, script.Status);
        Assert.Equal(IntakeExceptionKind.ExtractionFailed, Assert.Single(script.OpenExceptions).Kind);
    }

    [Fact]
    public void ScriptsLeftWithoutAttemptsAreQueuedInsteadOfRetriedForever()
    {
        var script = NewScript();
        script.TryBeginProcessing(Guid.CreateVersion7(), Now, Lease, 1);

        Assert.False(script.FailExhausted(Now, 1));
        Assert.True(script.FailExhausted(Now.Add(Lease).AddSeconds(1), 1));
        Assert.Equal(IntakeExceptionKind.ExtractionFailed, Assert.Single(script.OpenExceptions).Kind);
    }

    [Fact]
    public void TranscribedAnswersFollowTheExamsPrintedOrderAndUnknownTargetsGoLast()
    {
        var (first, second, third) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var (partA, partB) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        IReadOnlyList<ExamAnchorResponse> anchors =
        [
            Anchor(Guid.Empty, null, string.Empty),
            Anchor(first, null, "1"),
            Anchor(second, null, "2"),
            Anchor(second, partA, "2(a)"),
            Anchor(second, partB, "2(b)"),
            Anchor(Guid.Empty, null, string.Empty),
            Anchor(third, null, "10")
        ];

        var script = MatchedScript(out var lease);
        script.RecordAnswers(lease, "Fake",
        [
            Reading("old", 1m),
            new AnswerReading(second, partB, "2(b)", "x", 1m, "1"),
            new AnswerReading(third, null, "10", "x", 1m, "1"),
            new AnswerReading(second, partA, "2(a)", "x", 1m, "1"),
            new AnswerReading(first, null, "1", "x", 1m, "1")
        ], 0.6m, Now);

        Assert.Equal(["1", "2(a)", "2(b)", "10", "old"], IntakeViews.InExamOrder(script.Answers, anchors).Select(answer => answer.Label));
        Assert.Equal(5, IntakeViews.InExamOrder(script.Answers, []).Count);
    }

    private static ExamAnchorResponse Anchor(Guid question, Guid? part, string label)
    {
        return new ExamAnchorResponse(question, part, label, label, "Stem", "ShortText", true, 0, []);
    }

    private static Script MatchedScript(out Guid lease)
    {
        var script = NewScript();
        lease = Guid.CreateVersion7();
        script.TryBeginProcessing(lease, Now, Lease, 5);
        script.RecordScanClean(lease, "ClamAV", Now);
        script.Match(lease, Guid.CreateVersion7(), "CSC/1", MatchMethod.Qr, Now);
        return script;
    }

    private static AnswerReading Reading(string label, decimal confidence)
    {
        return new AnswerReading(Guid.CreateVersion7(), null, label, $"Answer {label}", confidence, "2");
    }

    private static IntakeBatch NewBatch()
    {
        return IntakeBatch.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.Booklet, "Hall A",
            new DateOnly(2026, 12, 1), 30, "lead-1");
    }

    private static Script NewScript()
    {
        return Script.Create(Guid.CreateVersion7(), "script.pdf", "intake/key/original.pdf", new string('A', 64), 2048, 3, null, "lead-1", Now);
    }
}
