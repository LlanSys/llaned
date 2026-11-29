namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>One rendered page: the decoded QR text (if any), the embedded text layer (if any) and a greyscale PNG.</summary>
internal sealed record ScriptPdfPage(int PageNumber, string? QrText, string? TextLayer, byte[] Png);
