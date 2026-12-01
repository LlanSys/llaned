namespace LE.Infrastructure.Configuration;

/// <summary>
/// Grading:BedrockNova. Amazon Nova on Bedrock through the Converse API, signed with the AWS default credential
/// chain. Nova 2 Lite has no in-region endpoint, so the default model is the US geographic inference profile.
/// </summary>
public sealed class BedrockNovaGradingSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string Region { get; init; } = "us-east-1";

    public string Model { get; init; } = "us.amazon.nova-2-lite-v1:0";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(Region);
}
