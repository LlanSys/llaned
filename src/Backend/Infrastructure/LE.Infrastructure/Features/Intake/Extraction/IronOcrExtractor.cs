using IronOcr;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// IronOCR adapter. Reads each rendered page locally (no network call) with IronOCR's handwriting reader by default,
/// then segments the lines by the booklet's printed labels. The licence key comes only from configuration.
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
            using var ocrInput = new OcrInput();
            ocrInput.LoadImage(page.Png.ToArray());

            if (handwriting)
            {
                var result = ocr.ReadHandwriting(ocrInput);
                lines.AddRange(result.TextLines.OrderBy(line => line.LineRect.Y).ThenBy(line => line.LineRect.X)
                    .Select(line => new ExtractedLine(page.PageNumber, line.TextInLine ?? string.Empty, Confidence(line.LineConf))));
            }
            else
            {
                var result = ocr.Read(ocrInput);
                lines.AddRange(result.Pages.SelectMany(item => item.Lines)
                    .Select(line => new ExtractedLine(page.PageNumber, line.Text ?? string.Empty, Confidence(line.Confidence))));
            }
        }

        return Task.FromResult(new ScriptExtractionResult(Name, AnswerSegmenter.Segment(lines, input.Anchors)));
    }

    /// <summary>IronOCR reports 0 to 100 for text and 0 to 1 for some readers; normalise to 0 to 1.</summary>
    private static decimal Confidence(double value)
    {
        var scaled = value > 1 ? value / 100d : value;
        return (decimal)Math.Clamp(double.IsNaN(scaled) ? 0 : scaled, 0, 1);
    }
}
