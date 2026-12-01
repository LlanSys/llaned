namespace LE.SharedKernel.Features.Grading.Scripts.Dtos;

/// <summary>Provider, model, prompt version, request id, tokens, estimated cost, duration and attempts for one grade.</summary>
public sealed record GradingAuditResponse(
    string? Provider,
    string? Model,
    string? PromptVersion,
    string? RequestId,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    long DurationMs,
    int Attempts);
