using System.Globalization;

namespace LE.Application.Features.Grading.Common;

/// <summary>
/// The hard stop before spend goes over a limit: a script is graded only when the run's spend so far plus its estimate
/// stays within the per-run limit, and the workspace's spend this month plus the estimate stays within the monthly
/// budget. Returns the reason to pause the run, or null when the script may be graded.
/// </summary>
public static class GradingCostGuard
{
    public static string? Check(decimal runSpent, decimal monthSpent, decimal estimate, decimal? runLimit, decimal? monthLimit)
    {
        if (runLimit is { } run && runSpent + estimate > run)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"Paused before going over the run cost limit of ${run:0.##} (spent ${runSpent:0.##}). Raise Grading:MaxRunCostUsd, then resume.");
        }

        if (monthLimit is { } month && monthSpent + estimate > month)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"Paused before going over the monthly grading budget of ${month:0.##}. Raise Grading:MonthlyBudgetUsd, then resume.");
        }

        return null;
    }
}
