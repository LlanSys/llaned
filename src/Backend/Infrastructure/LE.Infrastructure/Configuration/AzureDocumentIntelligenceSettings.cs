namespace LE.Infrastructure.Configuration;

/// <summary>Intake:Extraction:AzureDocumentIntelligence. Off by default; the endpoint and key come from a secret store.</summary>
public sealed class AzureDocumentIntelligenceSettings
{
    public bool Enabled
    {
        get; init;
    }

    public string Endpoint { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string ModelId { get; init; } = "prebuilt-read";

    public bool IsConfigured => Enabled && Uri.TryCreate(Endpoint, UriKind.Absolute, out _) && !string.IsNullOrWhiteSpace(Key);
}
