using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Private storage and upload limits for intake scripts (section IntakeScripts).</summary>
public sealed class IntakeScriptSettings
{
    public const string SectionName = "IntakeScripts";

    /// <summary>Local, Azurite or AzureBlob.</summary>
    [Required]
    public string Provider { get; init; } = "Local";

    [Required]
    public string ContainerName { get; init; } = "intake-scripts";

    public string? ConnectionString
    {
        get; init;
    }
    public string? ContainerUri
    {
        get; init;
    }

    /// <summary>Folder for the Local provider, relative to the API content root unless absolute. Never served publicly.</summary>
    [Required]
    public string LocalRootPath { get; init; } = "App_Data/intake-scripts";

    [Range(1, 209_715_200)]
    public long MaxFileBytes { get; init; } = 52_428_800;

    [Range(1, 500)]
    public int MaxPages { get; init; } = 40;
}
