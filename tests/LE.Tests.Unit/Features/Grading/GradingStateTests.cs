using LE.Application.Features.Grading.Common;
using LE.Domain.Features.Grading.Common;
using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Runs.Events;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.Domain.Features.Grading.Scripts.Events;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingStateTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(15);
    private static readonly GradingAudit Audit = new("Fake", "fake-grader", "g1-x", "req", 100, 20, 0.01m, 5, null);

    [Fact]
    public void GradesAreLeasedRecordedAndBecomeCurrent()
    {
        var grade = NewGrade();
        var lease = Guid.CreateVersion7();
        Assert.True(grade.TryBeginGrading(lease, Now, Lease, 3));
        Assert.False(grade.TryBeginGrading(Guid.CreateVersion7(), Now, Lease, 3));

        grade.RecordGrade(lease, 10m, [Answer(4m, needsReview: false), Answer(9m, needsReview: false, max: 5m)], null, Audit, Now);

        Assert.Equal(ScriptGradeStatus.Graded, grade.Status);
        Assert.Equal(9m, grade.TotalMarks);
        Assert.True(grade.IsCurrent);
        Assert.Null(grade.LeaseId);
        Assert.Equal(0.01m, grade.EstimatedCostUsd);
        Assert.Contains(grade.DomainEvents, item => item is ScriptGradedEvent { NeedsReview: false, TotalMarks: 9m });
        Assert.Throws<GradingRuleException>(() => grade.RecordGrade(lease, 10m, [], null, Audit, Now));

        grade.Supersede();
        Assert.False(grade.IsCurrent);
    }

    [Fact]
    public void FlaggedAnswersOrAWholeScriptReasonNeedReview()
    {
        var flagged = NewGrade();
        var lease = Begin(flagged);
        flagged.RecordGrade(lease, 10m, [Answer(2m, needsReview: true)], null, Audit, Now);
        Assert.Equal(ScriptGradeStatus.NeedsReview, flagged.Status);
        Assert.Equal(1, flagged.ReviewCount);

        var refused = NewGrade();
        lease = Begin(refused);
        refused.RecordGrade(lease, 10m, [], "The model declined to grade this script.", Audit, Now);
        Assert.Equal(ScriptGradeStatus.NeedsReview, refused.Status);
        Assert.Equal("The model declined to grade this script.", refused.StatusDetail);
    }

    [Fact]
    public void RetriesBackOffFailuresStopAndDeferralsKeepTheirAttempt()
    {
        var grade = NewGrade();
        var lease = Begin(grade);
        grade.Retry(lease, Now.AddMinutes(1), "Unavailable.");
        Assert.Equal(ScriptGradeStatus.Pending, grade.Status);
        Assert.False(grade.TryBeginGrading(Guid.CreateVersion7(), Now, Lease, 3));

        lease = Guid.CreateVersion7();
        Assert.True(grade.TryBeginGrading(lease, Now.AddMinutes(1), Lease, 3));
        Assert.Equal(2, grade.Attempts);
        grade.Defer(lease, Now.AddMinutes(2), "Paused.");
        Assert.Equal(1, grade.Attempts);

        lease = Guid.CreateVersion7();
        Assert.True(grade.TryBeginGrading(lease, Now.AddMinutes(2), Lease, 3));
        grade.Fail(lease, "Access denied.", null);
        Assert.Equal(ScriptGradeStatus.Failed, grade.Status);
        Assert.False(grade.IsCurrent);

        var stuck = NewGrade();
        Begin(stuck);
        Assert.True(stuck.FailExhausted(Now.Add(Lease), 1));
        Assert.Equal(ScriptGradeStatus.Failed, stuck.Status);
    }

    [Fact]
    public void RunsCompleteFromTheirTallyAndHonourTheirLifecycle()
    {
        var run = GradingRun.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, GradingTrigger.BatchReady, "Fake", "fake-grader", 3,
            "System", Now);

        run.Begin(Now);
        Assert.Equal(GradingRunStatus.Running, run.Status);

        run.Refresh(new GradingRunTally(3, 1, 2, 0, 0, 100, 10, 0.5m), Now);
        Assert.Equal(GradingRunStatus.Running, run.Status);

        run.Pause("Over the limit.", Now);
        Assert.Equal(GradingRunStatus.Paused, run.Status);
        run.Refresh(new GradingRunTally(3, 0, 3, 0, 0, 100, 10, 0.5m), Now);
        Assert.Equal(GradingRunStatus.Paused, run.Status);
        run.Resume();
        run.Refresh(new GradingRunTally(3, 0, 2, 1, 0, 120, 12, 0.6m), Now);
        Assert.Equal(GradingRunStatus.CompletedWithReview, run.Status);
        Assert.Contains(run.DomainEvents, item => item is GradingRunCompletedEvent { NeedsReview: 1 });

        run.Reopen();
        Assert.Equal(GradingRunStatus.Running, run.Status);
        run.Refresh(new GradingRunTally(3, 0, 3, 0, 0, 120, 12, 0.6m), Now);
        Assert.Equal(GradingRunStatus.Completed, run.Status);
        Assert.Throws<GradingRuleException>(() => run.Cancel("lead-1", Now));

        var failed = GradingRun.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 2, GradingTrigger.Manual, "Fake", "f", 1, "lead", Now);
        failed.Refresh(new GradingRunTally(1, 0, 0, 0, 1, 0, 0, 0m), Now);
        Assert.Equal(GradingRunStatus.Failed, failed.Status);

        var cancelled = GradingRun.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 2, GradingTrigger.Manual, "Fake", "f", 1, "lead", Now);
        cancelled.Cancel("lead-1", Now);
        Assert.Equal(GradingRunStatus.Cancelled, cancelled.Status);
        Assert.Throws<GradingRuleException>(cancelled.Reopen);
        Assert.Throws<GradingRuleException>(() => GradingRun.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1,
            GradingTrigger.Manual, "Fake", "f", 0, "lead", Now));
    }

    [Fact]
    public void TalliesCountEachScriptsLatestGradeAndAllSpend()
    {
        var script = Guid.CreateVersion7();
        var other = Guid.CreateVersion7();
        var tally = GradingRunTallies.Compute(
        [
            Row(script, ScriptGradeStatus.NeedsReview, Now, 0.2m),
            Row(script, ScriptGradeStatus.Graded, Now.AddMinutes(5), 0.3m),
            Row(other, ScriptGradeStatus.Pending, Now, 0m)
        ]);

        Assert.Equal(new GradingRunTally(2, 1, 1, 0, 0, 30, 2, 0.5m), tally);
    }

    [Fact]
    public void StoredPageImagesDecodeAndShrinkToTheConfiguredEdge()
    {
        var pixels = new byte[300 * 200];

        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = (byte)(index % 251);
        }

        var decoded = GrayPngDecoder.TryDecode(PngEncoder.EncodeGray(pixels, 300, 200));
        Assert.NotNull(decoded);
        Assert.Equal(pixels, decoded!.Pixels);
        Assert.Null(GrayPngDecoder.TryDecode([1, 2, 3]));

        var fitted = GrayImageScaler.FitWithin(decoded, 150);
        Assert.Equal((150, 100), (fitted.Width, fitted.Height));
        Assert.Same(decoded, GrayImageScaler.FitWithin(decoded, 2000));
    }

    [Fact]
    public void GradeAnswersFollowTheSchemesTargetOrderAndUnknownTargetsGoLast()
    {
        var (first, second, third) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var (partA, partB) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        IReadOnlyList<GradableTargetResponse> targets =
        [
            new(first, null, "1", "Mcq", 2m, ["A", "B"]),
            new(second, partA, "2(a)", "Essay", 5m, []),
            new(second, partB, "2(b)", "Essay", 5m, []),
            new(third, null, "10", "Essay", 5m, [])
        ];

        var grade = NewGrade();
        grade.RecordGrade(Begin(grade), 17m,
        [
            Answer(1m, false) with { QuestionId = Guid.CreateVersion7(), Label = "old" },
            Answer(1m, false) with { QuestionId = second, PartId = partB, Label = "2(b)" },
            Answer(1m, false) with { QuestionId = third, Label = "10" },
            Answer(1m, false) with { QuestionId = second, PartId = partA, Label = "2(a)" },
            Answer(1m, false) with { QuestionId = first, Label = "1" }
        ], null, Audit, Now);

        Assert.Equal(["1", "2(a)", "2(b)", "10", "old"], GradingViews.InExamOrder(grade.Answers, targets).Select(answer => answer.Label));
        Assert.Equal(5, GradingViews.InExamOrder(grade.Answers, []).Count);
    }

    private static ScriptGradeRow Row(Guid scriptId, ScriptGradeStatus status, DateTimeOffset createdAt, decimal cost)
    {
        return new ScriptGradeRow(Guid.CreateVersion7(), Guid.Empty, scriptId, Guid.Empty, null, status, null, 0m, 10m, 0, false, 1, 2,
            cost > 0 ? 15 : 0, cost > 0 ? 1 : 0, cost, createdAt, null);
    }

    private static Guid Begin(ScriptGrade grade)
    {
        var lease = Guid.CreateVersion7();
        Assert.True(grade.TryBeginGrading(lease, Now, Lease, 3));
        return lease;
    }

    private static ScriptGrade NewGrade()
    {
        return ScriptGrade.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), "CSC/1", 1, 2, Now.AddMinutes(-1));
    }

    private static AnswerGradeDraft Answer(decimal score, bool needsReview, decimal max = 5m)
    {
        return new AnswerGradeDraft(Guid.CreateVersion7(), null, "1", GradingMethod.Model, "Text", null, score, max, 0.9m, false, "1", needsReview,
            needsReview ? "Low confidence." : null, [new CriterionScoreDraft(0, "Idea", score, max, "Reason.")]);
    }
}
