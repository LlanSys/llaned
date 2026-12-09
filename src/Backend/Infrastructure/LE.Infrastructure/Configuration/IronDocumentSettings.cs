namespace LE.Infrastructure.Configuration;

/// <summary>Documents:Iron. The licence key comes only from user-secrets or a secret store; empty uses IronOCR's.</summary>
public sealed class IronDocumentSettings
{
    public string? LicenseKey
    {
        get; init;
    }
}
