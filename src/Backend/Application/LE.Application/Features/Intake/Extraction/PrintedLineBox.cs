namespace LE.Application.Features.Intake.Extraction;

/// <summary>A line found by the printed-text pass, with its vertical extent in page pixels.</summary>
public sealed record PrintedLineBox(string Text, decimal Confidence, int Top, int Bottom);
