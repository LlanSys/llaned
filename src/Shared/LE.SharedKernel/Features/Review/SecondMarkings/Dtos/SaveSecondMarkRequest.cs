namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>The second marker's mark for one answer. The comment stays with staff.</summary>
public sealed class SaveSecondMarkRequest
{
    public decimal? Mark
    {
        get; set;
    }
    public string? Comment
    {
        get; set;
    }

    /// <summary>The second marking's row version as the marker last saw it.</summary>
    public string RowVersion { get; set; } = string.Empty;
}
