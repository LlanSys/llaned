using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Components;

/// <summary>What the second marker has typed for one answer.</summary>
public sealed class SecondMarkEdit(SecondMarkResponse answer)
{
    public decimal? Mark { get; set; } = answer.Mark;

    public string? Comment { get; set; } = answer.Comment;

    public bool IsChanged => Mark != answer.Mark || (Comment ?? string.Empty) != (answer.Comment ?? string.Empty);
}
