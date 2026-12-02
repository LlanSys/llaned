namespace LE.Infrastructure.Configuration;

/// <summary>Intake background processing, answer extraction and submission windows (section Intake).</summary>
public sealed class IntakeSettings
{
    public const string SectionName = "Intake";

    public IntakeProcessingSettings Processing { get; init; } = new();

    public IntakeExtractionSettings Extraction { get; init; } = new();

    public IntakeWindowSettings Windows { get; init; } = new();
}
