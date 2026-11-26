namespace LE.UI.Blazor.Configuration;

internal sealed class DataProtectionSettings
{
    public const string SectionName = "DataProtection";

    public string ApplicationName { get; init; } = "LlanEd";
    public string? KeysPath { get; init; }
}
