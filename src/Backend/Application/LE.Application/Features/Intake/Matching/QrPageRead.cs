namespace LE.Application.Features.Intake.Matching;

/// <summary>The raw QR text decoded from one page, or null when no QR code could be read.</summary>
public sealed record QrPageRead(int PageNumber, string? Text);
