using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.Scripts.Enums;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class ScriptReviewTests
{
    [Fact]
    public void AnUnflaggedSuggestionStandsAndAFlaggedOneWaits()
    {
        var script = Script(Answer(7m), Answer(5m, flagged: true));

        Assert.Equal(7m, script.TotalMarks);
        Assert.Equal(1, script.UnsettledFlagCount);
        Assert.Equal(1, script.MissingCount);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10.01)]
    public void AMarkOutsideTheQuestionIsRefused(double mark)
    {
        var script = Script(Answer(7m));

        Assert.Throws<ReviewRuleException>(() => script.SaveAnswer(script.Answers.Single().Id, (decimal)mark, "Why", null));
        Assert.Equal(7m, script.TotalMarks);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void MarksUpToTheLimitsAreSaved(int mark)
    {
        var script = Script(Answer(7m));

        var answer = script.SaveAnswer(script.Answers.Single().Id, mark, "Why", "Well done");

        Assert.Equal(mark, answer.FinalMark);
        Assert.Equal(AnswerDecision.Overridden, answer.Decision);
        Assert.Equal("Well done", answer.StudentComment);
        Assert.Equal(7m, answer.SuggestedMark);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void ChangingASuggestionNeedsAReason(string? reason)
    {
        var script = Script(Answer(7m));

        Assert.Throws<ReviewRuleException>(() => script.SaveAnswer(script.Answers.Single().Id, 6m, reason, null));
    }

    [Fact]
    public void MarkingByHandNeedsNoReason()
    {
        var script = Script(Answer(null));

        script.SaveAnswer(script.Answers.Single().Id, 6m, null, null);

        Assert.Equal(6m, script.TotalMarks);
    }

    [Fact]
    public void ApprovalWaitsForEveryFlag()
    {
        var script = Script(Answer(7m, flagged: true));
        Assert.Throws<ReviewRuleException>(() => script.Approve(Marker, Now));

        script.SaveAnswer(script.Answers.Single().Id, 7m, null, null);
        script.Approve(Marker, Now);

        Assert.True(script.IsApproved);
        Assert.Equal(7m, script.TotalMarks);
    }

    [Fact]
    public void ApprovalWaitsForEveryMark()
    {
        var script = Script(Answer(7m), Answer(null));

        Assert.Throws<ReviewRuleException>(() => script.Approve(Marker, Now));
    }

    [Fact]
    public void ApprovalRefusesMoreThanTheExamsMaximum()
    {
        var source = Source(Answer(10m), Answer(10m)) with
        {
            MaxMarks = 15m
        };

        var script = ScriptReview.Create(Guid.NewGuid(), source);

        Assert.Throws<ReviewRuleException>(() => script.Approve(Marker, Now));
        Assert.False(script.IsClean);
    }

    [Fact]
    public void AnApprovedScriptMustBeReopenedToChange()
    {
        var script = Script(Answer(7m));
        script.Approve(Marker, Now);
        var answerId = script.Answers.Single().Id;
        Assert.Throws<ReviewRuleException>(() => script.SaveAnswer(answerId, 6m, "Why", null));

        script.Reopen();
        script.SaveAnswer(answerId, 6m, "Why", null);

        Assert.Equal(6m, script.TotalMarks);
        Assert.Throws<ReviewRuleException>(script.Reopen);
    }

    [Fact]
    public void BulkApprovalTakesOnlyCleanUntouchedScripts()
    {
        Assert.True(Script(Answer(7m)).IsClean);
        Assert.False(Script(Answer(7m, flagged: true)).IsClean);
        Assert.False(Script(Answer(null)).IsClean);
        Assert.False(ScriptReview.Create(Guid.NewGuid(), Source(Answer(7m)) with
        {
            GradeId = null
        }).IsClean);

        var touched = Script(Answer(7m));
        touched.SaveAnswer(touched.Answers.Single().Id, 7m, null, "Nice");
        Assert.False(touched.IsClean);

        var settled = Script(Answer(7m, flagged: true));
        settled.SaveAnswer(settled.Answers.Single().Id, 7m, null, null);
        Assert.False(settled.IsClean);

        var approved = Script(Answer(7m));
        approved.Approve(Marker, Now);
        Assert.False(approved.IsClean);
        approved.Reopen();
        Assert.False(approved.IsClean);

        var excluded = Script(Answer(7m));
        excluded.Exclude();
        Assert.False(excluded.IsClean);
    }

    [Fact]
    public void ANewGradeReplacesUntouchedMarks()
    {
        var question = Guid.NewGuid();
        var source = Source(Answer(7m, questionId: question));
        var script = ScriptReview.Create(Guid.NewGuid(), source);

        Assert.True(script.Sync(source with
        {
            GradeId = Guid.NewGuid(),
            Answers = [Answer(9m, questionId: question)]
        }));

        Assert.Equal(9m, script.TotalMarks);
        Assert.Single(script.Answers);
    }

    [Fact]
    public void TheSameGradeChangesNothing()
    {
        var source = Source(Answer(7m));
        var script = ScriptReview.Create(Guid.NewGuid(), source);
        var revision = script.Revision;

        Assert.False(script.Sync(source));
        Assert.Equal(revision, script.Revision);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANewGradeLeavesTouchedOrApprovedMarksUntilAsked(bool approve)
    {
        var question = Guid.NewGuid();
        var source = Source(Answer(7m, questionId: question));
        var script = ScriptReview.Create(Guid.NewGuid(), source);

        if (approve)
        {
            script.Approve(Marker, Now);
        }
        else
        {
            script.SaveAnswer(script.Answers.Single().Id, 6m, "Why", "Mine");
        }

        var newer = source with
        {
            GradeId = Guid.NewGuid(),
            Answers = [Answer(9m, questionId: question)]
        };

        Assert.False(script.Sync(newer));
        Assert.Equal(approve ? 7m : 6m, script.TotalMarks);

        script.UseNewGrade(newer);

        Assert.Equal(9m, script.TotalMarks);
        Assert.False(script.IsApproved);
        Assert.Null(script.Answers.Single().StudentComment);
        Assert.Throws<ReviewRuleException>(() => script.UseNewGrade(newer));
    }

    [Fact]
    public void EveryChangeRaisesTheRevision()
    {
        var script = Script(Answer(7m));
        var before = script.Revision;
        script.SaveAnswer(script.Answers.Single().Id, 7m, null, "Only the comment");
        Assert.True(script.Revision > before);
    }
}
