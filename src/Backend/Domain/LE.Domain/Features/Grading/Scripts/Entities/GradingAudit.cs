namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>
/// How a grade was produced: provider, model, prompt version (hash of the template), vendor request id, tokens,
/// estimated cost, duration and the model's raw JSON, gzip-compressed. Page images are referenced, never copied.
/// </summary>
public sealed record GradingAudit(
    string Provider,
    string Model,
    string PromptVersion,
    string? RequestId,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    long DurationMs,
    byte[]? RawResponse);
