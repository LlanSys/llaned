using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Scripts.Entities;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>Queues a run for a ready batch, with a pending grade for each of its ready, matched scripts.</summary>
internal static class GradingRunFactory
{
    public static async Task<(GradingRun? Run, string? Problem)> CreateAsync(
        IGradingUnitOfWork unit,
        BatchForGrading batch,
        int schemeVersion,
        GradingTrigger trigger,
        string provider,
        string model,
        string actorId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(batch.Status, "ReadyForGrading", StringComparison.Ordinal))
        {
            return (null, "Only a batch that is ready for grading can be graded.");
        }

        if (batch.Scripts.Count == 0)
        {
            return (null, "The batch has no scripts ready for grading.");
        }

        var run = GradingRun.Create(batch.BatchId, batch.ExamId, batch.CourseOfferingId, schemeVersion, trigger, provider, model, batch.Scripts.Count,
            actorId, now);

        await unit.Runs.CreateAsync(run, cancellationToken).ConfigureAwait(false);

        foreach (var script in batch.Scripts)
        {
            var grade = ScriptGrade.Create(run.Id, batch.BatchId, batch.ExamId, batch.CourseOfferingId, script.ScriptId, script.StudentId,
                script.RegistrationNumber, schemeVersion, script.PageCount, now);

            await unit.ScriptGrades.CreateAsync(grade, cancellationToken).ConfigureAwait(false);
        }

        return (run, null);
    }

    public static async Task<BatchForGrading?> ReadBatchAsync(ISender sender, Guid batchId, CancellationToken cancellationToken)
    {
        return (await sender.Send(new GetScriptsForGradingQuery(batchId), cancellationToken).ConfigureAwait(false)).Data;
    }

    /// <summary>A batch may have at most one unfinished run at a time.</summary>
    public static Task<bool> HasOpenRunAsync(IGradingUnitOfWork unit, Guid batchId, CancellationToken cancellationToken)
    {
        return unit.Runs.AnyAsync(run => run.BatchId == batchId
            && (run.Status == GradingRunStatus.Queued || run.Status == GradingRunStatus.Running || run.Status == GradingRunStatus.Paused), cancellationToken);
    }
}
