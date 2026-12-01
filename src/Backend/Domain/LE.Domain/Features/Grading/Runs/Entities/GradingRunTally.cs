namespace LE.Domain.Features.Grading.Runs.Entities;

/// <summary>Counts and spend over a run's latest grade per script, computed by the caller from the run's script grades.</summary>
public sealed record GradingRunTally(
    int Total,
    int Pending,
    int Graded,
    int NeedsReview,
    int Failed,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd);
