using LE.Infrastructure.Utilities;
using PDFtoImage;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>
/// The built-in reader: PDFium (through PDFtoImage) draws pages and PdfPig reads their text. Docnet was replaced because
/// it crashed the process on Linux while closing documents.
/// </summary>
internal sealed class PdfiumPageReader : IScriptPageReader
{
    public int CountPages(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return document.NumberOfPages;
    }

    public IReadOnlyDictionary<int, string> ReadText(byte[] pdf, int maxPages)
    {
        using var document = PdfDocument.Open(pdf);
        var texts = new Dictionary<int, string>();

        foreach (var page in document.GetPages().Take(maxPages).Where(page => !ScriptMarkup.IsOn(page)))
        {
            var text = ContentOrderTextExtractor.GetText(page);

            if (!string.IsNullOrWhiteSpace(text))
            {
                texts[page.Number] = text;
            }
        }

        return texts;
    }

    public IReadOnlyList<GrayImage> Render(byte[] pdf, int dpi, int maxPages)
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("Script pages can only be rendered on Windows, Linux or macOS.");
        }

        var pages = new List<GrayImage>();
        var options = new RenderOptions { Dpi = dpi, WithAnnotations = true, BackgroundColor = SKColors.White };

        // PDFium must not run alongside QuestPDF's Skia; see NativePdfLock. PDFtoImage serialises PDFium itself.
        lock (NativePdfLock.Instance)
        {
            // CA1416: the platform check above throws first on anything that is not Windows, Linux or macOS.
#pragma warning disable CA1416
            var count = Math.Min(Conversion.GetPageCount(pdf, password: null), maxPages);

            foreach (var bitmap in Conversion.ToImages(pdf, ..count, password: null, options))
#pragma warning restore CA1416
            {
                using (bitmap)
                {
                    pages.Add(GrayBitmap.From(bitmap));
                }
            }
        }

        return pages;
    }
}
