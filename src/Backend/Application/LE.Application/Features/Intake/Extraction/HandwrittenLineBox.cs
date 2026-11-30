namespace LE.Application.Features.Intake.Extraction;

/// <summary>A line found by the handwriting pass, with its position in page pixels.</summary>
public sealed record HandwrittenLineBox(string Text, decimal Confidence, int Top, int Bottom, int Left);
