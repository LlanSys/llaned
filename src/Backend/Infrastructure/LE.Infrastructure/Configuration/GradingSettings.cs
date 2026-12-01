using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>
/// Grading (section Grading). Provider is Auto, Fake, AnthropicApi, BedrockClaude, BedrockNova or FoundryClaude; Auto
/// takes the first enabled and configured provider in the order Bedrock Claude, Bedrock Nova, Foundry, Anthropic API.
/// Model overrides the chosen provider's default model. Prices are US dollars per million tokens, for estimates.
/// </summary>
public sealed class GradingSettings
{
    public const string SectionName = "Grading";

    [Required]
    public string Provider { get; init; } = "Auto";

    public string Model { get; init; } = string.Empty;

    [Range(400, 8000)]
    public int MaxImageEdge { get; init; } = 2000;

    [Range(0.0, 1.0)]
    public decimal ReviewThreshold { get; init; } = 0.7m;

    public bool ReviewDiagrams { get; init; } = true;

    public bool SkipModelForTypedObjective { get; init; } = true;

    /// <summary>The most one run may cost, in US dollars; 0 means no limit.</summary>
    [Range(0.0, 100_000.0)]
    public decimal MaxRunCostUsd { get; init; } = 25m;

    /// <summary>The most one workspace may spend on grading per calendar month (UTC), in US dollars; 0 means no limit.</summary>
    [Range(0.0, 1_000_000.0)]
    public decimal MonthlyBudgetUsd { get; init; } = 100m;

    [Range(1024, 128_000)]
    public int MaxTokens { get; init; } = 16_000;

    /// <summary>Claude effort: low, medium, high, xhigh or max.</summary>
    [Required]
    public string Effort { get; init; } = "high";

    [Range(1, 100_000)]
    public int EstimatedTokensPerPage { get; init; } = 4_000;

    [Range(0, 200_000)]
    public int EstimatedPromptTokens { get; init; } = 3_000;

    [Range(0, 128_000)]
    public int EstimatedOutputTokens { get; init; } = 8_000;

    /// <summary>Prices by model id; models without an entry use DefaultPrice.</summary>
    public Dictionary<string, GradingPriceSettings> PricePerMTok { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public GradingPriceSettings DefaultPrice { get; init; } = new() { InputPerMillion = 5m, OutputPerMillion = 25m };

    public GradingProcessingSettings Processing { get; init; } = new();

    public AnthropicApiGradingSettings AnthropicApi { get; init; } = new();

    public BedrockClaudeGradingSettings BedrockClaude { get; init; } = new();

    public BedrockNovaGradingSettings BedrockNova { get; init; } = new();

    public FoundryClaudeGradingSettings FoundryClaude { get; init; } = new();

    public FakeGradingSettings Fake { get; init; } = new();
}
