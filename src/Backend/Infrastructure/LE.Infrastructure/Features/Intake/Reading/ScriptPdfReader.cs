using LE.Infrastructure.Utilities;
using PDFtoImage;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using ZXing;
using ZXing.Common;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>
/// Reads script PDFs without System.Drawing: PDFium (through PDFtoImage) rasterises pages, annotations included, which
/// are flattened to greyscale on white; ZXing decodes the booklet QR from those raw bytes; PdfPig reads any embedded
/// text layer. Docnet was replaced because it crashed the process on Linux while closing documents.
/// </summary>
internal sealed class ScriptPdfReader
{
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
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("Script pages can only be rendered on Windows, Linux or macOS.");
        }

        var pages = new List<(byte[] Gray, int Width, int Height)>();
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
                    pages.Add((ToGray(bitmap), bitmap.Width, bitmap.Height));
                }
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

    /// <summary>
    /// Luminance of each pixel, composited onto white. Pages are rendered on a white background, so alpha is normally
    /// opaque; compositing keeps any transparent area white. Rows may be padded, so each row starts at RowBytes.
    /// </summary>
    private static byte[] ToGray(SKBitmap bitmap)
    {
        using var bgra = bitmap.ColorType == SKColorType.Bgra8888 ? null : bitmap.Copy(SKColorType.Bgra8888);
        var source = bgra ?? bitmap;
        var pixels = source.GetPixelSpan();
        var width = source.Width;
        var gray = new byte[width * source.Height];

        for (var y = 0; y < source.Height; y++)
        {
            var row = y * source.RowBytes;

            for (var x = 0; x < width; x++)
            {
                var offset = row + (x * 4);
                var alpha = pixels[offset + 3];
                var luminance = (pixels[offset + 2] * 299 + pixels[offset + 1] * 587 + pixels[offset] * 114) / 1000;
                gray[(y * width) + x] = (byte)((luminance * alpha + 255 * (255 - alpha)) / 255);
            }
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
