using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Application.Features.Intake.Students;

/// <summary>
/// "Latest upload wins", enforced when a window closes. Each upload normally supersedes the student's earlier ones,
/// but two uploads arriving at the same moment (a double click, two devices) can both stay active. Before closing,
/// every student's newest active upload is kept and the rest are superseded, so only one script per student is graded.
/// </summary>
public static class LatestUploadPerStudent
{
    /// <summary>Supersedes all but each student's newest active upload in the batch; returns how many were superseded.</summary>
    public static async Task<int> EnforceAsync(IIntakeUnitOfWork unit, Guid batchId, string actorId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(unit);

        var active = await unit.Scripts.ListAsync(query => query
            .Where(script => script.BatchId == batchId && script.SubmittedByStudentId != null
                && script.Status != ScriptStatus.Excluded && script.Status != ScriptStatus.Superseded)
            .Select(script => new { script.Id, script.SubmittedByStudentId, script.UploadedAt }), cancellationToken).ConfigureAwait(false);

        var older = active
            .GroupBy(script => script.SubmittedByStudentId)
            .SelectMany(uploads => uploads.OrderByDescending(script => script.UploadedAt).ThenByDescending(script => script.Id).Skip(1))
            .Select(script => script.Id)
            .ToList();

        foreach (var id in older)
        {
            var script = await unit.Scripts.LoadAsync(id, cancellationToken).ConfigureAwait(false);
            script?.Supersede(actorId, now);
        }

        return older.Count;
    }
}
