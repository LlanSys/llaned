namespace LE.SharedKernel.Features.Review.Common.Dtos;

/// <summary>An action that must say why, on a batch as the user last saw it.</summary>
public sealed class ReviewCommentRequest
{
    public string Comment { get; set; } = string.Empty;

    public string RowVersion { get; set; } = string.Empty;
}
