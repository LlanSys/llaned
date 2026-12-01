using LE.Application.Features.Grading.Scoring;

namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// The prompt (system text, instructions and output schema) and the script's page images in order. Targets are the
/// structured form of the instructions; vendor adapters send only the prompt and images.
/// </summary>
public sealed record GradingModelRequest(GradingPromptContent Prompt, IReadOnlyList<GradingPageImage> Pages, IReadOnlyList<GradingTarget> Targets);
