using IronPdf;
using IronSoftware.Drawing;
using LE.Infrastructure.Features.Intake.Reading;
using LE.Infrastructure.Utilities;
using SkiaSharp;

namespace LE.Infrastructure.Features.Documents.IronTools;

/// <summary>Script PDFs through IronPDF. PdfPig still finds the pages that were written on, so that rule is the same for both readers.</summary>
internal sealed class IronPdfPageReader : IScriptPageReader
{
    public IronPdfPageReader(string key)
    {
        License.LicenseKey = key;
    }

    // IronPDF carries its own PDFium, so every call takes the lock; see NativePdfLock.
    public int CountPages(byte[] pdf)
    {
        lock (NativePdfLock.Instance)
        {
            using var document = new PdfDocument(pdf);
            return document.PageCount;
        }
    }

    public IReadOnlyDictionary<int, string> ReadText(byte[] pdf, int maxPages)
    {
        var marked = ScriptMarkup.Pages(pdf, maxPages);
        var texts = new Dictionary<int, string>();

        lock (NativePdfLock.Instance)
        {
            using var document = new PdfDocument(pdf);

            foreach (var number in Enumerable.Range(1, Math.Min(document.PageCount, maxPages)).Where(number => !marked.Contains(number)))
            {
                var text = document.ExtractTextFromPage(number - 1);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    texts[number] = text;
                }
            }
        }

        return texts;
    }

    public IReadOnlyList<GrayImage> Render(byte[] pdf, int dpi, int maxPages)
    {
        var pages = new List<GrayImage>();

        lock (NativePdfLock.Instance)
        {
            using var document = new PdfDocument(pdf);

            for (var index = 0; index < Math.Min(document.PageCount, maxPages); index++)
            {
                using var image = document.PageToBitmap(index, dpi);
                using var bitmap = SKBitmap.Decode(image.ExportBytes(AnyBitmap.ImageFormat.Png));
                pages.Add(GrayBitmap.From(bitmap));
            }
        }

        return pages;
    }
}
