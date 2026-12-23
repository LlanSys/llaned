namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>A mark for every answer, with the reason: a marker's suggestion, or the third marker's decision.</summary>
public sealed class SettleMarksRequest
{
    public IReadOnlyList<SettledMarkRequest> Marks { get; set; } = [];
    public string Reason { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
}
