using Docnet.Core;
using Docnet.Core.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using ZXing;
using ZXing.Common;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>
/// Reads script PDFs without System.Drawing: PDFium (Docnet.Core) rasterises pages to BGRA, which is flattened to
/// greyscale on white; ZXing decodes the booklet QR from those raw bytes; PdfPig reads any embedded text layer.
/// </summary>
internal sealed class ScriptPdfReader
{
    /// <summary>
    /// PDFium is not thread-safe: two documents rendered at the same time can crash the process (seen on Linux when
    /// two test classes rendered in parallel). Every Docnet call goes through this lock.
    /// </summary>
    private static readonly Lock PdfiumLock = new();

    /// <summary>Counts pages, or throws <see cref="InvalidDataException"/> when the file is not a readable PDF.</summary>
    public int CountPages(byte[] pdf)
    {
        try
        {
            using var document = PdfDocument.Open(pdf);
            return document.NumberOfPages;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new InvalidDataException("The file is not a readable PDF.", exception);
        }
    }

    public IReadOnlyList<ScriptPdfPage> Read(byte[] pdf, int dpi, int maxPages)
    {
        var texts = ReadText(pdf, maxPages);

        return RenderGray(pdf, dpi, maxPages)
            .Select((page, index) => new ScriptPdfPage(index + 1, DecodeQr(page.Gray, page.Width, page.Height), texts.GetValueOrDefault(index + 1),
                PngEncoder.EncodeGray(page.Gray, page.Width, page.Height)))
            .ToList();
    }

    /// <summary>
    /// Rasterises each page to greyscale on white. Annotations are drawn too: pen and tablet edits (ink annotations)
    /// are how a digitally annotated script carries its handwriting, and without that flag PDFium renders the page as
    /// if nothing were written.
    /// </summary>
    internal static List<(byte[] Gray, int Width, int Height)> RenderGray(byte[] pdf, int dpi, int maxPages)
    {
        var pages = new List<(byte[] Gray, int Width, int Height)>();

        lock (PdfiumLock)
        {
            using var document = DocLib.Instance.GetDocReader(pdf, new PageDimensions(dpi / 72d));
            var count = Math.Min(document.GetPageCount(), maxPages);

            for (var index = 0; index < count; index++)
            {
                using var page = document.GetPageReader(index);
                var width = page.GetPageWidth();
                var height = page.GetPageHeight();
                pages.Add((Flatten(page.GetImage(RenderFlags.RenderAnnotations), width, height), width, height));
            }
        }

        return pages;
    }

    internal static string? DecodeQr(byte[] gray, int width, int height)
    {
        var reader = new BarcodeReaderGeneric
        {
            AutoRotate = true,
            Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true }
        };

        // The booklet prints its QR in the page header, so try the top band first, then the whole page.
        var band = Math.Max(1, height / 5);
        var header = reader.Decode(new RGBLuminanceSource(gray[..(width * band)], width, band, RGBLuminanceSource.BitmapFormat.Gray8));
        return header?.Text ?? reader.Decode(new RGBLuminanceSource(gray, width, height, RGBLuminanceSource.BitmapFormat.Gray8))?.Text;
    }

    /// <summary>PDFium leaves unpainted areas transparent; composite onto white, then take luminance.</summary>
    private static byte[] Flatten(byte[] bgra, int width, int height)
    {
        var gray = new byte[width * height];

        for (var pixel = 0; pixel < gray.Length; pixel++)
        {
            var offset = pixel * 4;
            var alpha = bgra[offset + 3];
            var luminance = (bgra[offset + 2] * 299 + bgra[offset + 1] * 587 + bgra[offset] * 114) / 1000;
            gray[pixel] = (byte)((luminance * alpha + 255 * (255 - alpha)) / 255);
        }

        return gray;
    }

    /// <summary>
    /// Reads each page's embedded text. A page that carries markup annotations (pen or tablet ink, typed comments,
    /// stamps, filled form fields) reports no text layer: its answers live in the annotations, not the page text, so it
    /// must go to a reader that sees the rendered page. Otherwise a printed booklet written on digitally would be read
    /// from its printed questions alone and graded as blank.
    /// </summary>
    private static Dictionary<int, string> ReadText(byte[] pdf, int maxPages)
    {
        var texts = new Dictionary<int, string>();
        using var document = PdfDocument.Open(pdf);

        foreach (var page in document.GetPages().Take(maxPages))
        {
            if (HasMarkup(page))
            {
                continue;
            }

            var text = ContentOrderTextExtractor.GetText(page);

            if (!string.IsNullOrWhiteSpace(text))
            {
                texts[page.Number] = text;
            }
        }

        return texts;
    }

    /// <summary>Links and pop-up notes carry no answer content; any other annotation does.</summary>
    internal static bool HasMarkup(UglyToad.PdfPig.Content.Page page)
    {
        return page.GetAnnotations().Any(annotation =>
            annotation.Type is not (UglyToad.PdfPig.Annotations.AnnotationType.Link or UglyToad.PdfPig.Annotations.AnnotationType.Popup));
    }
}
