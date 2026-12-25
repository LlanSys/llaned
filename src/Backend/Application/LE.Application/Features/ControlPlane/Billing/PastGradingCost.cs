namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>A grade's stored totals, used only when its calls were not recorded one by one.</summary>
public sealed record PastGradingCost(
    Guid ScriptGradeId,
    string Provider,
    string Model,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    DateTimeOffset GradedAt);
