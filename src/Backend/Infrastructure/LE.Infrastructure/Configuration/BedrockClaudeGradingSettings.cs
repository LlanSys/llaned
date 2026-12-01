namespace LE.Infrastructure.Configuration;

/// <summary>
/// Grading:BedrockClaude. Claude on Amazon Bedrock through the Mantle Messages endpoint, signed with the AWS default
/// credential chain (an IAM role when deployed on AWS, or AWS_ACCESS_KEY_ID and AWS_SECRET_ACCESS_KEY locally).
/// Model ids carry the anthropic. prefix.
/// </summary>
public sealed class BedrockClaudeGradingSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string Region { get; init; } = "us-east-1";

    public string Model { get; init; } = "anthropic.claude-opus-5-5";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(Region);
}
