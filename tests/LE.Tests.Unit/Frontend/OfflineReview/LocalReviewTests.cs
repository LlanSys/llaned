using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.UI.Rcl.Features.Review.Offline.Model;
using static LE.Tests.Unit.Frontend.OfflineReview.OfflineScripts;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>
/// Marking offline follows the server's rules, so the lecturer sees their marks at once and is told straight away what
/// would be refused. Steps that stay online are switched off in the offline view.
/// </summary>
public sealed class LocalReviewTests
{
    private static readonly Guid AnswerA = Guid.CreateVersion7();
    private static readonly Guid AnswerB = Guid.CreateVersion7();

    [Fact]
    public void SavingTheSuggestedMarkAcceptsItAndUpdatesTheTotal()
    {
        var script = Script(First, "v1", Answer(AnswerA, 6m), Answer(AnswerB, 4m, 4m, decision: "Accepted"));

        var result = LocalReview.SaveAnswer(script, AnswerA, 6m, null, " Good work ");

        Assert.Null(result.Error);
        var answer = result.Script!.Answers.Single(item => item.Id == AnswerA);
        Assert.Equal("Accepted", answer.Decision);
        Assert.Equal("Good work", answer.StudentComment);
        Assert.Equal(10m, result.Script.TotalMarks);
    }

    [Fact]
    public void ChangingTheSuggestedMarkNeedsAReason()
    {
        var script = Script(First, "v1", Answer(AnswerA, 6m));

        var refused = LocalReview.SaveAnswer(script, AnswerA, 8m, "  ", null);
        var saved = LocalReview.SaveAnswer(script, AnswerA, 8.125m, "Method was right", null);

        Assert.Contains("reason", refused.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Overridden", saved.Script!.Answers[0].Decision);
        Assert.Equal(8.13m, saved.Script.Answers[0].FinalMark);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10.5)]
    public void AMarkOutsideTheQuestionsRangeIsRefused(double mark)
    {
        var script = Script(First, "v1", Answer(AnswerA, null));

        var result = LocalReview.SaveAnswer(script, AnswerA, (decimal)mark, "Reason", null);

        Assert.Equal("The mark for question " + script.Answers[0].Label + " must be between 0 and 10.", result.Error);
    }

    [Fact]
    public void AnApprovedOrLockedScriptCannotChange()
    {
        var approved = Script(First, "v1", Answer(AnswerA, 6m, 6m, decision: "Accepted")) with
        {
            Status = "Approved"
        };

        var locked = Script(First, "v1", Answer(AnswerA, 6m)) with
        {
            IsLocked = true
        };

        Assert.NotNull(LocalReview.SaveAnswer(approved, AnswerA, 6m, null, null).Error);
        Assert.NotNull(LocalReview.SaveAnswer(locked, AnswerA, 6m, null, null).Error);
        Assert.NotNull(LocalReview.Approve(approved).Error);
    }

    [Fact]
    public void ApprovingNeedsEveryFlagSettledAndEveryAnswerMarked()
    {
        var flagged = Script(First, "v1", Answer(AnswerA, 6m, flagged: true), Answer(AnswerB, 4m, 4m, decision: "Accepted"));
        var unmarked = Script(First, "v1", Answer(AnswerA, 6m), Answer(AnswerB, 4m, 4m, decision: "Accepted"));
        var ready = Script(First, "v1", Answer(AnswerA, 6m, 6m, flagged: true, decision: "Accepted"), Answer(AnswerB, 4m, 4m, decision: "Accepted"));

        Assert.Equal("Settle every flagged answer before approving.", LocalReview.Approve(flagged).Error);
        Assert.Equal("Mark every answer before approving.", LocalReview.Approve(unmarked).Error);
        Assert.Equal("Approved", LocalReview.Approve(ready).Script!.Status);
    }

    [Fact]
    public void TheViewShowsPendingAndConflictingChangesButNotRefusedOnesAndSwitchesOffOnlineSteps()
    {
        var script = Script(First, "v1", Answer(AnswerA, 6m), Answer(AnswerB, 4m));
        OfflineChange[] changes =
        [
            Change(AnswerA, 6m, OfflineChangeStates.Pending),
            Change(AnswerB, 4m, OfflineChangeStates.Refused)
        ];

        var view = LocalReview.View(script, changes, canEdit: true);

        Assert.Equal(6m, view.Answers[0].FinalMark);
        Assert.Null(view.Answers[1].FinalMark);
        Assert.False(view.HasNewGrade);
        Assert.Null(view.Verdict);
        Assert.Equal(new ReviewPermissionsResponse(true, false, false, false, false), view.Permissions);
        Assert.False(LocalReview.View(script, changes, canEdit: false).Permissions.CanMark);
    }

    [Fact]
    public void TheBatchViewCountsApprovalsAndFlagsAsTheyStandOnTheDevice()
    {
        var flaggedAnswer = Guid.CreateVersion7();
        var approved = Script(First, "v1", Answer(AnswerA, 6m, 6m, decision: "Accepted")) with
        {
            Status = "Approved"
        };

        var flagged = Script(Second, "v1", Answer(flaggedAnswer, 3m, flagged: true));
        var batch = Batch(First, Second);

        var view = LocalReview.BatchView(batch, [approved, flagged], canEdit: true);

        Assert.Equal(1, view.Summary.Approved);
        Assert.Equal(1, view.Summary.Flagged);
        Assert.Equal(flaggedAnswer, Assert.Single(view.Flags).AnswerId);
        Assert.Empty(view.Sample);
        Assert.False(view.Permissions.CanModerate);
    }

    private static OfflineChange Change(Guid answerId, decimal mark, string state)
    {
        return new OfflineChange
        {
            Key = Guid.CreateVersion7().ToString("N"),
            Kind = OfflineMarking.SaveAnswer,
            ScriptId = First,
            ScriptRowVersion = "v1",
            AnswerId = answerId,
            Mark = mark,
            State = state
        };
    }

    private static ReviewBatchDetailResponse Batch(params Guid[] scripts)
    {
        var summary = new ReviewBatchSummaryResponse(Guid.CreateVersion7(), Guid.CreateVersion7(), "Final Exam", "CSC 101", "Programming", "Term 1",
            "G1", null, null, null, null, "Reviewing", scripts.Length, 0, 0, true, null, null);

        var rows = scripts.Select(id => new ReviewScriptSummaryResponse(id, "REG/1", "Amina Otieno", "InReview", 0m, 20m, 0, 1, false, true, false))
            .ToList();

        return new ReviewBatchDetailResponse(summary, "b1", null, rows, [], [], new ReviewPermissionsResponse(true, true, true, true, false));
    }
}
