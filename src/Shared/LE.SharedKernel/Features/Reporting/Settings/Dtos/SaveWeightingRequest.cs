namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

/// <summary>Sets a CAT weight. Scope is Workspace, Course or Offering; RowVersion is empty for a new one.</summary>
public sealed class SaveWeightingRequest
{
    public string Scope { get; set; } = "Course";

    public Guid? TargetId
    {
        get; set;
    }

    public int CatPercent { get; set; } = 30;

    public string? RowVersion
    {
        get; set;
    }
}
