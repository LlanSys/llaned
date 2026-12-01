namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// The model's answer: the outcome, its JSON (when completed), the vendor request id, token usage and, for a refusal
/// or truncation, a short reason safe to show to staff.
/// </summary>
public sealed record GradingModelResult(
    GradingModelOutcome Outcome,
    string? Json,
    string? RequestId,
    long InputTokens,
    long OutputTokens,
    string? Detail);
