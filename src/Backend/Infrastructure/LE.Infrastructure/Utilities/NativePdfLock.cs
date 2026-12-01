namespace LE.Infrastructure.Utilities;

/// <summary>
/// One process-wide lock for native PDF work: PDFium (Docnet) reading scripts and QuestPDF (Skia) generating booklets
/// and reports. PDFium is not thread-safe, and running it at the same time as Skia intermittently crashed the whole
/// process on Linux (the unit test host died mid-run; CI saw it as a hang). Every native PDF call goes through here.
/// </summary>
internal static class NativePdfLock
{
    public static readonly Lock Instance = new();
}
