namespace LE.Application.Features.Intake.Extraction;

/// <summary>A full-width horizontal strip of the page, in page pixels, that holds no confident printed text.</summary>
public sealed record AnswerBand(int Top, int Bottom)
{
    public int Height => Bottom - Top;
}
