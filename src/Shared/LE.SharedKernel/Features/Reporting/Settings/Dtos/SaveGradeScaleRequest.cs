namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

/// <summary>Sets a grade scale. Scope is Level (TargetKey is its name) or Programme (TargetKey is its id).</summary>
public sealed class SaveGradeScaleRequest
{
    public string Scope { get; set; } = "Programme";
    public string TargetKey { get; set; } = string.Empty;
    public int PassMark { get; set; } = 40;

    public IReadOnlyList<GradeBandDto> Bands { get; set; } = [];

    public string? RowVersion
    {
        get; set;
    }
}
