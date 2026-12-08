using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class BatchReviewTests
{
    [Fact]
    public void ABatchGoesFromReviewingToReleased()
    {
        var (batch, scripts) = InModeration();
        Assert.Equal(BatchReviewStatus.InModeration, batch.Status);

        AgreeAll(batch, scripts);
        batch.Accept(Moderator, Now);
        Assert.Equal(BatchReviewStatus.Final, batch.Status);

        batch.Release(Marker, Now);
        Assert.Equal(BatchReviewStatus.Released, batch.Status);
        Assert.Equal(Now, batch.ReleasedAt);
    }

    [Fact]
    public void SubmittingNeedsEveryScriptApproved()
    {
        var batch = Batch();
        var open = ScriptReview.Create(batch.Id, Source(Answer(5m)));

        Assert.Throws<ReviewRuleException>(() => batch.Submit(Marker, [Approved(batch, 50m), open], 40m, _ => 0, Now));
        Assert.Throws<ReviewRuleException>(() => batch.Submit(Marker, [], 40m, _ => 0, Now));
        Assert.Equal(BatchReviewStatus.Reviewing, batch.Status);
    }

    [Fact]
    public void SubmittingLeavesOutExcludedScripts()
    {
        var batch = Batch();
        var gone = ScriptReview.Create(batch.Id, Source(Answer(null)));
        gone.Exclude();

        batch.Submit(Marker, [Approved(batch, 50m), gone], 40m, _ => 0, Now);

        Assert.DoesNotContain(batch.CurrentSample, item => item.ScriptReviewId == gone.Id);
    }

    [Theory]
    [InlineData("InModeration")]
    [InlineData("Final")]
    [InlineData("Released")]
    public void LockedMarksRefuseEveryChange(string status)
    {
        var (batch, scripts) = InModeration();

        if (status != "InModeration")
        {
            AgreeAll(batch, scripts);
            batch.Accept(Moderator, Now);
        }

        if (status == "Released")
        {
            batch.Release(Marker, Now);
        }

        Assert.Equal(status, batch.Status.ToString());
        var script = scripts[0];
        Assert.Throws<ReviewRuleException>(() => script.SaveAnswer(script.Answers.Single().Id, 1m, "Why", null));
        Assert.Throws<ReviewRuleException>(() => script.Approve(Marker, Now));
        Assert.Throws<ReviewRuleException>(script.Reopen);
        Assert.Throws<ReviewRuleException>(() => script.UseNewGrade(Source(Answer(1m))));
        Assert.Throws<ReviewRuleException>(() => script.Sync(Source(Answer(1m))));
        Assert.Throws<ReviewRuleException>(() => script.Exclude());
        Assert.Throws<ReviewRuleException>(() => batch.RecordMarking(Marker, ReviewActionKind.AnswerSaved, null, null, Now));
        Assert.Throws<ReviewRuleException>(() => batch.RecordScriptsChanged(2));
        Assert.Throws<ReviewRuleException>(() => batch.Submit(Marker, scripts, 40m, _ => 0, Now));
    }

    [Fact]
    public void AQueryNeedsACommentAndBlocksAccepting()
    {
        var (batch, scripts) = InModeration();
        AgreeAll(batch, scripts.Skip(1));
        Assert.Throws<ReviewRuleException>(() => batch.Accept(Moderator, Now));
        Assert.Throws<ReviewRuleException>(() => batch.RecordVerdict(Moderator, scripts[0], ModerationVerdict.Query, " ", Now));

        batch.RecordVerdict(Moderator, scripts[0], ModerationVerdict.Query, "Too generous", Now);

        Assert.Throws<ReviewRuleException>(() => batch.Accept(Moderator, Now));
    }

    [Fact]
    public void AReturnedBatchUnlocksAndResubmitsWithTheQueriedScript()
    {
        var (batch, scripts) = InModeration(60);
        var queried = scripts.Single(script => script.Id == batch.CurrentSample.Last().ScriptReviewId);
        batch.RecordVerdict(Moderator, queried, ModerationVerdict.Query, "Look again", Now);
        Assert.Throws<ReviewRuleException>(() => batch.Return(Moderator, null, scripts, Now));

        batch.Return(Moderator, "See my query", scripts, Now);
        Assert.Equal(BatchReviewStatus.Returned, batch.Status);
        Assert.All(scripts, script => Assert.False(script.IsLocked));

        batch.Submit(Marker, scripts, 40m, size => size - 1, Now);

        Assert.Equal(2, batch.Round);
        Assert.Contains(batch.CurrentSample, item => item.ScriptReviewId == queried.Id && item.Verdict == ModerationVerdict.Pending);
        Assert.Null(batch.ReturnComment);
    }

    [Fact]
    public void ReopeningNeedsAReasonAndHidesReleasedMarks()
    {
        var (batch, scripts) = InModeration();
        AgreeAll(batch, scripts);
        batch.Accept(Moderator, Now);
        batch.Release(Marker, Now);
        Assert.Throws<ReviewRuleException>(() => batch.Reopen("admin", "", scripts, Now));

        batch.Reopen("admin", "A mark was wrong", scripts, Now);

        Assert.Equal(BatchReviewStatus.Reviewing, batch.Status);
        Assert.Null(batch.ReleasedAt);
        Assert.All(scripts, script => Assert.False(script.IsLocked));
        Assert.Throws<ReviewRuleException>(() => batch.Reopen("admin", "Again", scripts, Now));
    }

    [Fact]
    public void OnlyFinalMarksAreReleased()
    {
        var (batch, _) = InModeration();

        Assert.Throws<ReviewRuleException>(() => batch.Release(Marker, Now));
        Assert.Throws<ReviewRuleException>(() => Batch().Release(Marker, Now));
    }

    [Fact]
    public void TheModeratorCanAddToTheSample()
    {
        var (batch, scripts) = InModeration(60);
        var extra = scripts.First(script => batch.CurrentSample.All(item => item.ScriptReviewId != script.Id));

        batch.AddToSample(Moderator, extra, Now);

        Assert.Contains(batch.CurrentSample, item => item.ScriptReviewId == extra.Id && item.IsAdded);
        Assert.Throws<ReviewRuleException>(() => batch.AddToSample(Moderator, extra, Now));
    }

    [Theory]
    [InlineData(Marker)]
    [InlineData("MARKER")]
    [InlineData("editor")]
    public void AnyoneWhoMarkedMayNotModerate(string user)
    {
        var batch = Batch();
        var scripts = Enumerable.Range(0, 60).Select(index => Approved(batch, 50m)).ToList();
        batch.RecordMarking("editor", ReviewActionKind.AnswerSaved, "R-1", null, Now);
        batch.Submit(Marker, scripts, 40m, _ => 0, Now);
        var sampled = scripts.Single(script => script.Id == batch.CurrentSample.First().ScriptReviewId);
        var other = scripts.First(script => batch.CurrentSample.All(item => item.ScriptReviewId != script.Id));

        Assert.Throws<ReviewSeparationException>(() => batch.RecordVerdict(user, sampled, ModerationVerdict.Agree, null, Now));
        Assert.Throws<ReviewSeparationException>(() => batch.AddToSample(user, other, Now));
        Assert.Throws<ReviewSeparationException>(() => batch.Accept(user, Now));
        Assert.Throws<ReviewSeparationException>(() => batch.Return(user, "No", scripts, Now));
    }

    [Fact]
    public void MarkersFromEarlierRoundsStillMayNotModerate()
    {
        var (batch, scripts) = InModeration();
        batch.Return(Moderator, "Again", scripts, Now);
        batch.Submit("second", scripts, 40m, _ => 0, Now);
        Assert.Throws<ReviewSeparationException>(() => batch.Accept(Marker, Now));

        batch.Reopen("admin", "Again", scripts, Now);
        batch.Submit("third", scripts, 40m, _ => 0, Now);

        Assert.Throws<ReviewSeparationException>(() => batch.Accept(Marker, Now));
        Assert.Throws<ReviewSeparationException>(() => batch.Accept("second", Now));
        AgreeAll(batch, scripts);
        batch.Accept(Moderator, Now);
    }
}
