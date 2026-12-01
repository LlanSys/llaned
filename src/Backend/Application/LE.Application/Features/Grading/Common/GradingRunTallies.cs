using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Application.Features.Grading.Common;

/// <summary>
/// Tallies a run: counts use each script's latest grade in the run (a re-grade replaces the earlier one), while
/// tokens and spend add up every grade the run paid for.
/// </summary>
public static class GradingRunTallies
{
    public static GradingRunTally Compute(IReadOnlyCollection<ScriptGradeRow> grades)
    {
        ArgumentNullException.ThrowIfNull(grades);
        var latest = grades.GroupBy(grade => grade.ScriptId)
            .Select(group => group.OrderByDescending(grade => grade.CreatedAt).ThenByDescending(grade => grade.Id).First())
            .ToList();

        return new GradingRunTally(
            latest.Count,
            latest.Count(grade => grade.Status == ScriptGradeStatus.Pending),
            latest.Count(grade => grade.Status == ScriptGradeStatus.Graded),
            latest.Count(grade => grade.Status == ScriptGradeStatus.NeedsReview),
            latest.Count(grade => grade.Status == ScriptGradeStatus.Failed),
            grades.Sum(grade => grade.InputTokens),
            grades.Sum(grade => grade.OutputTokens),
            grades.Sum(grade => grade.EstimatedCostUsd));
    }
}
