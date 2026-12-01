namespace LE.Infrastructure.Configuration;

/// <summary>Grading:FoundryClaude. Claude on Microsoft Foundry; the resource name and key come only from a secret store.</summary>
public sealed class FoundryClaudeGradingSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string Resource { get; init; } = string.Empty;

    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "claude-opus-5-5";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(Resource) && !string.IsNullOrWhiteSpace(ApiKey);
}
