namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>Sets up second marking for the batch's exam. Scope is Off, Sample or All.</summary>
public sealed class PlanSecondMarkingRequest
{
    public string Scope { get; set; } = "Off";
    public decimal TolerancePercent { get; set; } = 5m;
    public string? SecondMarkerId
    {
        get; set;
    }
    public string? ThirdMarkerId
    {
        get; set;
    }

    /// <summary>The batch's row version as the lecturer last saw it.</summary>
    public string RowVersion { get; set; } = string.Empty;
}
