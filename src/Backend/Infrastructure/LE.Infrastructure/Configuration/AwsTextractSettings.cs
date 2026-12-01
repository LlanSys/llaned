namespace LE.Infrastructure.Configuration;

/// <summary>
/// Intake:Extraction:AwsTextract. Amazon Textract DetectDocumentText per page image, signed with the AWS default
/// credential chain. Off by default.
/// </summary>
public sealed class AwsTextractSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string Region { get; init; } = "us-east-1";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(Region);
}
