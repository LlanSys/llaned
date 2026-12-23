using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class SecondMarkingTests
{
    private const string Second = "second-marker";
    private const string Third = "third-marker";

    [Fact]
    public void WithoutSecondMarkingABatchGoesStraightToModeration()
    {
        var batch = Batch();

        var added = batch.Submit(Marker, [Approved(batch, 50m)], 40m, _ => 0, Now);

        Assert.Empty(added);
        Assert.Equal(BatchReviewStatus.InModeration, batch.Status);
    }

    [Theory]
    [InlineData(50, 55, 52.5)]
    [InlineData(50, 45, 47.5)]
    [InlineData(50, 50, 50)]
    public void CloseTotalsSettleOnTheAverageAndGoToModeration(double first, double second, double settled)
    {
        var (batch, scripts, markings) = InSecondMarking((decimal)first);
        Assert.All(scripts, script => Assert.True(script.IsLocked));

        Finish(batch, scripts, markings, markings[0], (decimal)second);

        Assert.Equal(SecondMarkingOutcome.Averaged, markings[0].Outcome);
        Assert.Equal((decimal)settled, scripts[0].TotalMarks);
        Assert.Equal((decimal)settled, scripts[0].Answers.Single().FinalMark);
        Assert.Equal(((decimal)first, (decimal?)(decimal)second), (markings[0].FirstTotal, markings[0].SecondTotal));
        Assert.Equal(BatchReviewStatus.InModeration, batch.Status);
        Assert.NotEmpty(batch.CurrentSample);
    }

    [Fact]
    public void ABatchWaitsUntilEveryScriptIsSettled()
    {
        var (batch, scripts, markings) = InSecondMarking(50m, 60m);

        Finish(batch, scripts, markings, markings[0], 50m);
        Assert.Equal(BatchReviewStatus.InSecondMarking, batch.Status);

        Finish(batch, scripts, markings, markings[1], 60m);
        Assert.Equal(BatchReviewStatus.InModeration, batch.Status);
    }

    [Fact]
    public void LargerDifferencesAreAgreedByTheOtherMarkerWithAReason()
    {
        var (batch, scripts, markings) = InSecondMarking(50m);
        var marking = markings[0];
        Finish(batch, scripts, markings, marking, 55.01m);
        Assert.Equal(SecondMarkingStatus.Differs, marking.Status);
        Assert.Equal(50m, scripts[0].TotalMarks);
        Assert.Throws<ReviewRuleException>(() => marking.Accept(MarkingSide.First, Marker, Now));
        Assert.Throws<ReviewRuleException>(() => marking.Propose(MarkingSide.Second, Marks(marking, 54m), " "));

        marking.Propose(batch.EnsureSide(Second, marking), Marks(marking, 54m), "The method is right");
        Assert.Throws<ReviewRuleException>(() => marking.Accept(batch.EnsureSide(Second, marking), Second, Now));
        marking.Accept(batch.EnsureSide(Marker, marking), Marker, Now);
        Step(batch, scripts, markings, marking, Marker);

        Assert.Equal((SecondMarkingOutcome.Agreed, 54m), (marking.Outcome, scripts[0].TotalMarks));
        Assert.Equal((50m, (decimal?)55.01m), (marking.Marks.Single().FirstMark, marking.Marks.Single().Mark));
        Assert.Contains(batch.Actions, action => action.Kind == ReviewActionKind.SecondMarkingSettled
            && action.Comment == "First 50, second 55.01, settled 54. The method is right");
    }

    [Fact]
    public void AThirdMarkerDecidesWhenTheMarkersCannotAgree()
    {
        var (batch, scripts, markings) = InSecondMarking(50m);
        var marking = markings[0];
        Finish(batch, scripts, markings, marking, 80m);
        Assert.Throws<ReviewRuleException>(() => marking.Decide(Third, Marks(marking, 70m), "Fair", Now));
        Assert.Throws<ReviewSeparationException>(() => batch.EnsureSide(Third, marking));

        batch.EnsureCanSendToThirdMarker(marking);
        marking.SendToThirdMarker("We read question 1 differently");
        Step(batch, scripts, markings, marking, Marker);
        Assert.Throws<ReviewSeparationException>(() => batch.EnsureThirdMarker(Marker));
        Assert.Throws<ReviewSeparationException>(() => batch.EnsureThirdMarker(Second));
        batch.EnsureThirdMarker(Third);
        marking.Decide(Third, Marks(marking, 70m), "Fair", Now);
        Step(batch, scripts, markings, marking, Third);

        Assert.Equal((SecondMarkingOutcome.ThirdMarker, 70m), (marking.Outcome, scripts[0].TotalMarks));
        Assert.Equal(BatchReviewStatus.InModeration, batch.Status);
    }

    [Fact]
    public void WithoutAThirdMarkerTheLeadMustChooseOneFirst()
    {
        var (batch, scripts, markings) = InSecondMarking(50m);
        Finish(batch, scripts, markings, markings[0], 80m);
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, null, markings, Now);
        Assert.Throws<ReviewRuleException>(() => batch.EnsureCanSendToThirdMarker(markings[0]));

        // The person who marked this script can never decide it, even after someone replaced them.
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, "another", Second, markings, Now);
        Assert.Throws<ReviewRuleException>(() => batch.EnsureCanSendToThirdMarker(markings[0]));
        markings[0].SendToThirdMarker("Differs");
        Assert.Throws<ReviewSeparationException>(() => markings[0].Decide(Second, Marks(markings[0], 60m), "Mine", Now));
    }

    [Fact]
    public void AveragedAnswersAlwaysAddUpToTheAveragedTotal()
    {
        var batch = Batch();
        var script = ScriptReview.Create(batch.Id, Source(Answer(1.01m), Answer(1.01m), Answer(1.01m)));
        script.Approve(Marker, Now);
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, Third, [], Now);
        var markings = batch.Submit(Marker, [script], 40m, _ => 0, Now);

        foreach (var mark in markings[0].Marks)
        {
            markings[0].SaveMark(mark.AnswerReviewId, 1.02m, null);
        }

        markings[0].Finish(Second, Now);
        Step(batch, [script], markings, markings[0], Second);

        // Three averages of 1.015 are 3.045; rounding each on its own would give 3.06.
        Assert.Equal(3.05m, script.TotalMarks);
        Assert.Equal(script.TotalMarks, script.Answers.Sum(answer => answer.FinalMark));
    }

    [Fact]
    public void FinishingNeedsEveryAnswerMarkedWithinItsMaximum()
    {
        var (_, _, markings) = InSecondMarking(50m);
        var answer = markings[0].Marks.Single().AnswerReviewId;

        Assert.Throws<ReviewRuleException>(() => markings[0].Finish(Second, Now));
        Assert.Throws<ReviewRuleException>(() => markings[0].SaveMark(answer, 100.5m, null));
        Assert.Throws<ReviewRuleException>(() => markings[0].SaveMark(answer, -1m, null));
        Assert.Throws<ReviewRuleException>(() => markings[0].SaveMark(Guid.NewGuid(), 1m, null));
    }

    [Theory]
    [InlineData(Second)]
    [InlineData("SECOND-MARKER")]
    [InlineData(Third)]
    [InlineData(Marker)]
    public void NoMarkerMayModerateTheBatch(string user)
    {
        var (batch, scripts, markings) = InSecondMarking(50m);
        Finish(batch, scripts, markings, markings[0], 50m);

        Assert.True(batch.IsBarredFromModerating(user));
        Assert.Throws<ReviewSeparationException>(() => batch.RecordVerdict(user, scripts[0], ModerationVerdict.Agree, null, Now));
        batch.RecordVerdict(Moderator, scripts[0], ModerationVerdict.Agree, null, Now);
        batch.Accept(Moderator, Now);
    }

    [Theory]
    [InlineData(Second)]
    [InlineData(Third)]
    public void SecondAndThirdMarkersCannotTouchTheFirstMarks(string user)
    {
        var batch = Batch();
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, Third, [], Now);

        Assert.Throws<ReviewSeparationException>(() => batch.RecordMarking(user, ReviewActionKind.AnswerSaved, null, null, Now));
        Assert.Throws<ReviewSeparationException>(() => batch.Submit(user, [Approved(batch, 50m)], 40m, _ => 0, Now));
    }

    [Fact]
    public void TheFirstMarksStayHiddenFromTheSecondMarkerUntilModeration()
    {
        var batch = Batch();
        var script = Approved(batch, 50m);
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, Third, [], Now);
        Assert.True(batch.HidesMarksFrom(Second));
        Assert.False(batch.HidesMarksFrom(Marker));
        Assert.False(batch.HidesMarksFrom(Third));

        var markings = batch.Submit(Marker, [script], 40m, _ => 0, Now);
        Assert.True(batch.HidesMarksFrom(Second));

        Finish(batch, [script], markings, markings[0], 50m);
        Assert.False(batch.HidesMarksFrom(Second));
    }

    [Fact]
    public void MarkersMustBeIndependentOfTheFirstMarksAndEachOther()
    {
        var batch = Batch();
        batch.RecordMarking("editor", ReviewActionKind.AnswerSaved, null, null, Now);

        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, null, null, [], Now));
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, "EDITOR", null, [], Now));
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, "editor", [], Now));
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, Second, [], Now));
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 51m, Second, null, [], Now));
        Assert.Equal(SecondMarkingScope.Off, batch.SecondMarkingScope);
    }

    [Fact]
    public void OnceStartedOnlyTheMarkersChangeAndANewOneStartsFromNothing()
    {
        var (batch, scripts, markings) = InSecondMarking(50m, 60m);
        batch.RecordSecondMarkSaved(Second);
        markings[0].SaveMark(markings[0].Marks.Single().AnswerReviewId, 10m, "Started");
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.Off, 5m, null, null, markings, Now));
        Assert.Throws<ReviewRuleException>(() => batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 10m, Second, Third, markings, Now));

        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, "new-second", Third, markings, Now);

        Assert.Null(markings[0].Marks.Single().Mark);
        Assert.Null(markings[0].Marks.Single().Comment);
        Assert.Throws<ReviewSeparationException>(() => batch.EnsureSecondMarker(Second));

        // Someone replaced after saving marks still may not moderate or speak for the first marker.
        Assert.True(batch.IsBarredFromModerating(Second));
        Assert.Null(batch.SideOf(Second, markings[0]));
        Assert.Equal(2, scripts.Count);
    }

    [Fact]
    public void AReturnedBatchIsOnlyMarkedAgainWhereMarksChanged()
    {
        var (batch, scripts, markings) = InSecondMarking(50m, 60m);
        Finish(batch, scripts, markings, markings[0], 52m);
        Finish(batch, scripts, markings, markings[1], 60m);
        batch.Return(Moderator, "Look again", scripts, Now);

        var changed = scripts.Single(script => script.Id == markings[1].ScriptReviewId);
        changed.Reopen();
        changed.SaveAnswer(changed.Answers.Single().Id, 70m, "Missed a page", null);
        changed.Approve(Marker, Now);
        var again = batch.Submit(Marker, scripts, 40m, _ => 0, Now, markings);

        Assert.Equal(BatchReviewStatus.InSecondMarking, batch.Status);
        Assert.Equal(changed.Id, Assert.Single(again).ScriptReviewId);
        Assert.Equal((false, true), (markings[0].IsSuperseded, markings[1].IsSuperseded));
        Assert.Equal((70m, 60m), (again[0].FirstTotal, markings[1].FirstTotal));
    }

    [Fact]
    public void AReturnedBatchWithUnchangedMarksGoesStraightBackToModeration()
    {
        var (batch, scripts, markings) = InSecondMarking(50m);
        Finish(batch, scripts, markings, markings[0], 52m);
        batch.Return(Moderator, "Look again", scripts, Now);

        Assert.Empty(batch.Submit(Marker, scripts, 40m, _ => 0, Now, markings));
        Assert.Equal((BatchReviewStatus.InModeration, 51m), (batch.Status, scripts[0].TotalMarks));
    }

    [Fact]
    public void ReopeningDuringSecondMarkingStartsUnfinishedScriptsAgain()
    {
        var (batch, scripts, markings) = InSecondMarking(50m, 60m);
        Finish(batch, scripts, markings, markings[0], 50m);

        batch.Reopen("admin", "Wrong scheme", scripts, Now, markings);

        Assert.Equal(BatchReviewStatus.Reviewing, batch.Status);
        Assert.Equal((false, true), (markings[0].IsSuperseded, markings[1].IsSuperseded));
        Assert.Equal(markings[1].ScriptReviewId, Assert.Single(batch.Submit(Marker, scripts, 40m, _ => 0, Now, markings)).ScriptReviewId);
    }

    [Fact]
    public void ASampleIsTenPercentWithAtLeastFiveScripts()
    {
        var batch = Batch();
        var scripts = Enumerable.Range(0, 60).Select(index => Approved(batch, 20m + index)).ToList();
        batch.PlanSecondMarking(Marker, SecondMarkingScope.Sample, 5m, Second, null, [], Now);

        var markings = batch.Submit(Marker, scripts, 40m, _ => 0, Now);

        Assert.Equal(6, markings.Count);
        Assert.Equal(6, markings.Select(marking => marking.ScriptReviewId).Distinct().Count());
    }

    [Fact]
    public void ANewBatchOfTheExamCopiesItsChoice()
    {
        var examId = Guid.NewGuid();
        var planned = BatchReview.Create(Guid.NewGuid(), examId, Guid.NewGuid(), 1);
        planned.PlanSecondMarking(Marker, SecondMarkingScope.Sample, 3m, Second, Third, [], Now);
        var next = BatchReview.Create(Guid.NewGuid(), examId, planned.CourseOfferingId, 1);

        next.CopySecondMarkingFrom(planned);

        Assert.Equal((SecondMarkingScope.Sample, 3m, Second, Third), (next.SecondMarkingScope, next.SecondMarkingTolerance, next.SecondMarkerId, next.ThirdMarkerId));
        Assert.Throws<ReviewRuleException>(() => Batch().CopySecondMarkingFrom(planned));
    }

    private static (BatchReview Batch, List<ScriptReview> Scripts, IReadOnlyList<SecondMarking> Markings) InSecondMarking(params decimal[] marks)
    {
        var batch = Batch();
        var scripts = marks.Select(mark => Approved(batch, mark)).ToList();
        batch.PlanSecondMarking(Marker, SecondMarkingScope.All, 5m, Second, Third, [], Now);
        var markings = batch.Submit(Marker, scripts, 40m, _ => 0, Now);
        Assert.Equal(BatchReviewStatus.InSecondMarking, batch.Status);
        return (batch, scripts, markings);
    }

    private static void Finish(BatchReview batch, IReadOnlyCollection<ScriptReview> scripts, IReadOnlyList<SecondMarking> markings, SecondMarking marking, decimal mark)
    {
        batch.RecordSecondMarkSaved(Second);
        marking.SaveMark(marking.Marks.Single().AnswerReviewId, mark, null);
        marking.Finish(Second, Now);
        Step(batch, scripts, markings, marking, Second);
    }

    private static void Step(BatchReview batch, IReadOnlyCollection<ScriptReview> scripts, IReadOnlyList<SecondMarking> markings, SecondMarking marking, string user)
    {
        batch.RecordSecondMarking(user, marking, scripts, markings, 40m, _ => 0, Now);
    }

    private static Dictionary<Guid, decimal> Marks(SecondMarking marking, decimal mark)
    {
        return marking.Marks.ToDictionary(item => item.AnswerReviewId, _ => mark);
    }
}
