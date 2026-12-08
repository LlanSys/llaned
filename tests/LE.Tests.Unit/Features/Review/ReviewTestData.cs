using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Scripts.Entities;

namespace LE.Tests.Unit.Features.Review;

internal static class ReviewTestData
{
    public const string Marker = "marker";
    public const string Moderator = "moderator";
    public static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    public static AnswerReviewSource Answer(decimal? suggested, bool flagged = false, decimal max = 10m, Guid? questionId = null)
    {
        return new AnswerReviewSource(questionId ?? Guid.NewGuid(), null, "1", max, suggested, flagged);
    }

    public static ScriptReviewSource Source(params AnswerReviewSource[] answers)
    {
        return new ScriptReviewSource(Guid.NewGuid(), Guid.NewGuid(), "R-1", 2, Guid.NewGuid(), 1, answers.Sum(answer => answer.MaxMarks), answers);
    }

    public static ScriptReview Script(params AnswerReviewSource[] answers)
    {
        return ScriptReview.Create(Guid.NewGuid(), Source(answers));
    }

    public static BatchReview Batch()
    {
        return BatchReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);
    }

    /// <summary>An approved script in the batch with a mark out of 100.</summary>
    public static ScriptReview Approved(BatchReview batch, decimal mark)
    {
        var script = ScriptReview.Create(batch.Id, Source(Answer(mark, max: 100m)));
        script.Approve(Marker, Now);
        return script;
    }

    public static (BatchReview Batch, List<ScriptReview> Scripts) InModeration(int scripts = 3)
    {
        var batch = Batch();
        var items = Enumerable.Range(0, scripts).Select(index => Approved(batch, 50m + index)).ToList();
        batch.Submit(Marker, items, 40m, _ => 0, Now);
        return (batch, items);
    }

    public static void AgreeAll(BatchReview batch, IEnumerable<ScriptReview> scripts)
    {
        foreach (var script in scripts)
        {
            batch.RecordVerdict(Moderator, script, LE.Domain.Features.Review.Batches.Enums.ModerationVerdict.Agree, null, Now);
        }
    }
}
