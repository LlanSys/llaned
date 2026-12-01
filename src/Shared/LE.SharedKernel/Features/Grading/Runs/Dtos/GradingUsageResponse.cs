namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>Tokens and estimated cost for a run, its average mark and the configured per-run cost limit (null when none).</summary>
public sealed record GradingUsageResponse(
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    decimal? AveragePercent,
    decimal? MaxRunCostUsd);
