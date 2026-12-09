namespace LE.Infrastructure.Configuration;

/// <summary>Which tool does a job. Empty means the built-in one.</summary>
public sealed class DocumentProviderSettings
{
    public string? Provider
    {
        get; init;
    }
}
