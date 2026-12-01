namespace LE.Domain.Features.Grading.Runs.Enums;

/// <summary>Why a run started: an intake batch became ready, a person asked, or the marking scheme was revised.</summary>
public enum GradingTrigger
{
    BatchReady = 1,
    Manual = 2,
    SchemeRevised = 3
}
