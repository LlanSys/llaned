namespace LE.Application.Features.Intake.Contracts;

/// <summary>A line of text read from a page, with the reader's confidence (0 to 1).</summary>
public sealed record ExtractedLine(int Page, string Text, decimal Confidence);
