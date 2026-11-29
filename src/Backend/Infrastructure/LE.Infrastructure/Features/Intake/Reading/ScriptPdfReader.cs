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
        var pages = new List<ScriptPdfPage>();

        using var document = DocLib.Instance.GetDocReader(pdf, new PageDimensions(dpi / 72d));
        var count = Math.Min(document.GetPageCount(), maxPages);

        for (var index = 0; index < count; index++)
        {
            using var page = document.GetPageReader(index);
            var width = page.GetPageWidth();
            var height = page.GetPageHeight();
            var gray = Flatten(page.GetImage(), width, height);
            pages.Add(new ScriptPdfPage(index + 1, DecodeQr(gray, width, height), texts.GetValueOrDefault(index + 1),
                PngEncoder.EncodeGray(gray, width, height)));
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

    private static Dictionary<int, string> ReadText(byte[] pdf, int maxPages)
    {
        var texts = new Dictionary<int, string>();
        using var document = PdfDocument.Open(pdf);

        foreach (var page in document.GetPages().Take(maxPages))
        {
            var text = ContentOrderTextExtractor.GetText(page);

            if (!string.IsNullOrWhiteSpace(text))
            {
                texts[page.Number] = text;
            }
        }

        return texts;
    }
}
