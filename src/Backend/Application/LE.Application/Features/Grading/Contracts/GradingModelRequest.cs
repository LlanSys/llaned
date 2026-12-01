namespace LE.Application.Features.Grading.Contracts;

/// <summary>The prompt (system text, instructions and output schema) and the script's page images in order.</summary>
public sealed record GradingModelRequest(GradingPromptContent Prompt, IReadOnlyList<GradingPageImage> Pages);
