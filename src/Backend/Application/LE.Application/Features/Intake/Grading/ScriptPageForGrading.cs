namespace LE.Application.Features.Intake.Grading;

/// <summary>A rendered page; ImageKey is null when the page image was not kept and must be rendered from the original.</summary>
public sealed record ScriptPageForGrading(int PageNumber, string? ImageKey);
