namespace LE.SharedKernel.Features.Review.Scripts.Dtos;

/// <summary>The lecturer's mark for one answer. Without a mark the answer waits for one. The reason stays internal; students see the comment.</summary>
public sealed class SaveAnswerRequest
{
    public decimal? Mark
    {
        get; set;
    }

    public string? InternalReason
    {
        get; set;
    }

    public string? StudentComment
    {
        get; set;
    }

    /// <summary>The script's row version as the lecturer last saw it.</summary>
    public string RowVersion { get; set; } = string.Empty;
}
