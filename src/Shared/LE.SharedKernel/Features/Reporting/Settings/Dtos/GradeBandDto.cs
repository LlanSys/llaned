namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

/// <summary>A grade and the lowest mark that earns it.</summary>
public sealed class GradeBandDto
{
    public string Grade { get; set; } = string.Empty;

    public int MinMark
    {
        get; set;
    }
}
