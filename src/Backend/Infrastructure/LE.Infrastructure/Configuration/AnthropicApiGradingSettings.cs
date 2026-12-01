namespace LE.Infrastructure.Configuration;

/// <summary>Grading:AnthropicApi. Claude through the Anthropic API; the key comes only from a secret store.</summary>
public sealed class AnthropicApiGradingSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "claude-opus-5-5";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(ApiKey);
}
