namespace LE.SharedKernel.Features.Review.Common.Dtos;

/// <summary>An action on a batch or script as the user last saw it. An old row version is refused as a conflict.</summary>
public sealed class ReviewChangeRequest
{
    public string RowVersion { get; set; } = string.Empty;
}
