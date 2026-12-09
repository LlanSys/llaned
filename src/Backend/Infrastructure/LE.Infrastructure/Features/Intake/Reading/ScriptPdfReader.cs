using LE.Infrastructure.Features.Documents;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>Reads script PDFs without System.Drawing: the chosen page reader opens them and the chosen QR reader finds the booklet code.</summary>
internal sealed class ScriptPdfReader(IScriptPageReader pageReader, IQrReader qr)
{
    /// <summary>Counts pages, or throws <see cref="InvalidDataException"/> when the file is not a readable PDF.</summary>
    public int CountPages(byte[] pdf)
    {
        try
        {
            return pageReader.CountPages(pdf);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new InvalidDataException("The file is not a readable PDF.", exception);
        }
    }

    public IReadOnlyList<ScriptPdfPage> Read(byte[] pdf, int dpi, int maxPages)
    {
        var texts = pageReader.ReadText(pdf, maxPages);

        return pageReader.Render(pdf, dpi, maxPages)
            .Select((page, index) => new ScriptPdfPage(index + 1, DecodeQr(page), texts.GetValueOrDefault(index + 1),
                PngEncoder.EncodeGray(page.Pixels, page.Width, page.Height)))
            .ToList();
    }

    private string? DecodeQr(GrayImage page)
    {
        // The booklet prints its QR in the page header, so try the top band first, then the whole page.
        var band = Math.Max(1, page.Height / 5);
        return qr.Read(page.Pixels[..(page.Width * band)], page.Width, band) ?? qr.Read(page.Pixels, page.Width, page.Height);
    }
}
