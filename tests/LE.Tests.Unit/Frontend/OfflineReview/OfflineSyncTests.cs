using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.UI.Rcl.Features.Review.Offline.Model;
using static LE.Tests.Unit.Frontend.OfflineReview.OfflineScripts;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>
/// What a sync does to the copy on the device: accepted changes leave the queue, conflicts wait for Keep Mine or Use
/// Theirs, refusals keep their reason, and the server's word on the copy (renewed, expired, ended) is taken.
/// </summary>
public sealed class OfflineSyncTests
{
    private static readonly Guid AnswerA = Guid.CreateVersion7();
    private static readonly Guid CopyId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void OnlyPendingChangesAreSentOldestFirst()
    {
        var copy = Copy(Change("k1"), Change("k2", OfflineChangeStates.Conflict), Change("k3"), Change("k4", OfflineChangeStates.Refused));

        var pending = OfflineSync.Pending(copy);

        Assert.Equal(["k1", "k3"], pending.Select(change => change.IdempotencyKey));
        Assert.All(pending, change => Assert.Equal(copy.CheckoutId, change.CheckoutId));
    }

    [Fact]
    public void AnAppliedChangeLeavesTheQueueAndTheServersScriptIsTaken()
    {
        var copy = Copy(Change("k1"));
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));
        var server = Script(First, "v2", Answer(AnswerA, 6m, 6m, decision: "Accepted"));

        var result = OfflineSync.Apply(copy, scripts, [Result("k1", OfflineMarking.Applied, "v2", server)], null);

        Assert.Equal(1, result.Applied);
        Assert.Empty(copy.Changes);
        Assert.Same(server, scripts[First]);
        Assert.Contains(First, result.ChangedScripts);
    }

    [Fact]
    public void AnAlreadyAppliedChangeIsFoldedInLocallyWithTheServersVersion()
    {
        var copy = Copy(Change("k1"));
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));

        OfflineSync.Apply(copy, scripts, [Result("k1", OfflineMarking.AlreadyApplied, "v3", null)], null);

        Assert.Empty(copy.Changes);
        Assert.Equal("v3", scripts[First].RowVersion);
        Assert.Equal(6m, scripts[First].Answers[0].FinalMark);
    }

    [Fact]
    public void AConflictKeepsTheChangeBesideTheServersScript()
    {
        var copy = Copy(Change("k1"));
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));
        var theirs = Script(First, "v5", Answer(AnswerA, 6m, 2m, decision: "Overridden"));

        var result = OfflineSync.Apply(copy, scripts, [Result("k1", OfflineMarking.Conflict, "v5", theirs, "Someone else changed this script.")], null);

        var change = Assert.Single(copy.Changes);
        Assert.Equal(1, result.Conflicts);
        Assert.Equal(OfflineChangeStates.Conflict, change.State);
        Assert.Same(theirs, change.Theirs);
        Assert.Equal("v1", scripts[First].RowVersion);
        Assert.Empty(OfflineSync.Pending(copy));
    }

    [Fact]
    public void ARefusalKeepsItsReasonUntilDismissed()
    {
        var copy = Copy(Change("k1"));
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));

        var result = OfflineSync.Apply(copy, scripts, [Result("k1", OfflineMarking.Refused, null, null, "The batch was submitted.")], null);

        Assert.Equal(1, result.Refused);
        Assert.Equal("The batch was submitted.", copy.Changes[0].Message);
        Assert.True(OfflineSync.Dismiss(copy, "k1"));
        Assert.Empty(copy.Changes);
    }

    [Fact]
    public void KeepMineSendsTheChangeAgainOnTheServersVersionUnderANewKey()
    {
        var theirs = Script(First, "v5", Answer(AnswerA, 6m, 2m, decision: "Overridden"));
        var conflict = Change("k1", OfflineChangeStates.Conflict);
        conflict.Theirs = theirs;
        var copy = Copy(conflict);
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));

        Assert.True(OfflineSync.Resolve(copy, scripts, "k1", keepMine: true, "k2"));

        var change = Assert.Single(copy.Changes);
        Assert.Equal(("k2", "v5", OfflineChangeStates.Pending), (change.Key, change.ScriptRowVersion, change.State));
        Assert.Null(change.Theirs);
        Assert.Same(theirs, scripts[First]);
    }

    [Fact]
    public void UseTheirsDropsTheChangeAndTakesTheServersScript()
    {
        var theirs = Script(First, "v5", Answer(AnswerA, 6m, 2m, decision: "Overridden"));
        var conflict = Change("k1", OfflineChangeStates.Conflict);
        conflict.Theirs = theirs;
        var copy = Copy(conflict);
        var scripts = Scripts(Script(First, "v1", Answer(AnswerA, 6m)));

        Assert.True(OfflineSync.Resolve(copy, scripts, "k1", keepMine: false, "k2"));

        Assert.Empty(copy.Changes);
        Assert.Same(theirs, scripts[First]);
        Assert.False(OfflineSync.Resolve(copy, scripts, "k1", keepMine: false, "k3"));
    }

    [Fact]
    public void TheServersStateRenewsTheCopyOrEndsIt()
    {
        var copy = Copy();
        var renewed = Now.AddDays(7);

        var kept = OfflineSync.Apply(copy, Scripts(), [], new OfflineCheckoutStateResponse(copy.CheckoutId, copy.BatchReviewId, OfflineCopy.Active, renewed, Now, false, null));
        Assert.False(kept.Wipe);
        Assert.Equal(renewed, copy.ExpiresAt);
        Assert.Equal(Now, copy.LastSyncAt);

        var ended = OfflineSync.Apply(copy, Scripts(), [], new OfflineCheckoutStateResponse(copy.CheckoutId, copy.BatchReviewId, OfflineCopy.Revoked, renewed, Now, true, "Revoked by the head of department."));
        Assert.True(ended.Wipe);
        Assert.Equal("Revoked by the head of department.", copy.Reason);
    }

    [Fact]
    public void ResultsForAnotherCopyAreIgnored()
    {
        var copy = Copy(Change("k1"));

        var result = OfflineSync.Apply(copy, Scripts(), [Result("k1", OfflineMarking.Applied, "v2", null) with { CheckoutId = Guid.CreateVersion7() }], null);

        Assert.Equal(0, result.Applied);
        Assert.Single(copy.Changes);
    }

    private static OfflineCopy Copy(params OfflineChange[] changes)
    {
        return new OfflineCopy
        {
            CheckoutId = CopyId,
            BatchReviewId = Guid.CreateVersion7(),
            ExpiresAt = Now.AddDays(3),
            Changes = [.. changes]
        };
    }

    private static OfflineChange Change(string key, string state = OfflineChangeStates.Pending)
    {
        return new OfflineChange
        {
            Key = key,
            Kind = OfflineMarking.SaveAnswer,
            ScriptId = First,
            ScriptRowVersion = "v1",
            AnswerId = AnswerA,
            Mark = 6m,
            State = state
        };
    }

    private static Dictionary<Guid, ReviewScriptDetailResponse> Scripts(params ReviewScriptDetailResponse[] scripts)
    {
        return scripts.ToDictionary(script => script.Id);
    }

    private static OfflineChangeResultResponse Result(string key, string outcome, string? version, ReviewScriptDetailResponse? script, string? message = null)
    {
        return new OfflineChangeResultResponse(key, CopyId, First, outcome, message, version, script);
    }
}
