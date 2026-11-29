namespace LE.Application.Features.Intake.Contracts;

/// <summary>One page: its number, any embedded text layer, and a PNG rendering for OCR.</summary>
public sealed record ScriptPageContent(int PageNumber, string? TextLayer, ReadOnlyMemory<byte> Png);
