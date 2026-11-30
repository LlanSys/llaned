using System.Buffers.Binary;
using IronOcr;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// IronOCR adapter. Reads each rendered page locally (no network call). In Handwriting mode (the default) a printed
/// pass reads the booklet's labels and stems, then the handwriting reader reads only the answer strips between them;
/// Printed mode uses the printed pass alone. The lines are then segmented by the booklet's printed labels. The
/// licence key comes only from configuration.
/// </summary>
internal sealed class IronOcrExtractor(IOptions<IntakeSettings> options) : IScriptExtractor
{
    private static readonly Lock LicenseLock = new();

    public string Name => "IronOcr";

    public Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var settings = options.Value.Extraction.IronOcr;

        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("Intake:Extraction:IronOcr:LicenseKey is not configured.");
        }

        lock (LicenseLock)
        {
            if (!string.Equals(License.LicenseKey, settings.LicenseKey, StringComparison.Ordinal))
            {
                License.LicenseKey = settings.LicenseKey;
            }
        }

        var handwriting = !string.Equals(settings.Mode, "Printed", StringComparison.OrdinalIgnoreCase);
        var ocr = new IronTesseract();
        var lines = new List<ExtractedLine>();

        foreach (var page in input.Pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var png = page.Png.ToArray();
            var printed = ReadPrinted(ocr, png);

            if (!handwriting)
            {
                lines.AddRange(printed.Select(line => new ExtractedLine(page.PageNumber, line.Text, line.Confidence)));
                continue;
            }

            lines.AddRange(ReadPrintedAndHandwriting(ocr, png, page.PageNumber, printed, cancellationToken));
        }

        return Task.FromResult(new ScriptExtractionResult(Name, AnswerSegmenter.Segment(lines, input.Anchors)));
    }

    /// <summary>
    /// Two passes, because the handwriting reader does not read the booklet's printed labels reliably: the printed pass
    /// keeps the booklet's own text with its position, and one handwriting pass over the whole page contributes only the
    /// lines that sit in the strips between them, where students write. One handwriting call per page: repeated calls on
    /// cropped strips stalled IronOCR's handwriting engine. Lines are returned top to bottom, so the segmenter sees the
    /// label, then the answer.
    /// </summary>
    private static List<ExtractedLine> ReadPrintedAndHandwriting(IronTesseract ocr, byte[] png, int pageNumber, IReadOnlyList<PrintedLineBox> printed,
        CancellationToken cancellationToken)
    {
        var (_, height) = PngSize(png);
        var bands = AnswerBandPlanner.Plan(printed, height);
        var written = new List<HandwrittenLineBox>();

        if (bands.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var ocrInput = new OcrInput();
            ocrInput.LoadImage(png);
            written.AddRange(ocr.ReadHandwriting(ocrInput).TextLines
                .Select(line => new HandwrittenLineBox((line.TextInLine ?? string.Empty).Trim(), Confidence(line.LineConf),
                    line.LineRect.Y, line.LineRect.Y + line.LineRect.Height, line.LineRect.X)));
        }

        return AnswerBandPlanner.Merge(printed, written, bands)
            .Select(line => new ExtractedLine(pageNumber, line.Text, line.Confidence)).ToList();
    }

    private static List<PrintedLineBox> ReadPrinted(IronTesseract ocr, byte[] png)
    {
        using var ocrInput = new OcrInput();
        ocrInput.LoadImage(png);
        var result = ocr.Read(ocrInput);
        return result.Pages.SelectMany(item => item.Lines)
            .Select(line => new PrintedLineBox((line.Text ?? string.Empty).Trim(), Confidence(line.Confidence), line.Y, line.Y + line.Height))
            .ToList();
    }

    /// <summary>Width and height from the PNG header (IHDR), which the page renderer always writes first.</summary>
    internal static (int Width, int Height) PngSize(byte[] png)
    {
        if (png.Length < 24 || png[12] != (byte)'I' || png[13] != (byte)'H' || png[14] != (byte)'D' || png[15] != (byte)'R')
        {
            throw new InvalidOperationException("The rendered page is not a PNG image.");
        }

        return (BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
    }

    /// <summary>IronOCR reports 0 to 100 for text and 0 to 1 for some readers; normalise to 0 to 1.</summary>
    private static decimal Confidence(double value)
    {
        var scaled = value > 1 ? value / 100d : value;
        return (decimal)Math.Clamp(double.IsNaN(scaled) ? 0 : scaled, 0, 1);
    }
}
