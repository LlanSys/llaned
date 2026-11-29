namespace LE.Application.Features.Intake.Extraction;

/// <summary>A line found by the printed-text pass, with its vertical extent in page pixels.</summary>
public sealed record PrintedLineBox(string Text, decimal Confidence, int Top, int Bottom);

/// <summary>A line found by the handwriting pass, with its position in page pixels.</summary>
public sealed record HandwrittenLineBox(string Text, decimal Confidence, int Top, int Bottom, int Left);

/// <summary>A full-width horizontal strip of the page, in page pixels, that holds no confident printed text.</summary>
public sealed record AnswerBand(int Top, int Bottom)
{
    public int Height => Bottom - Top;
}

/// <summary>
/// Plans the handwriting pass for a booklet page. The printed pass reads the booklet's own text (headers, question
/// labels and stems) reliably; handwriting readers do not. Lines the printed pass reads confidently are kept as printed
/// text, and the strips between them are where students write, so only those strips go to the handwriting reader.
/// Printed-pass lines below the confidence floor are usually handwriting misread as print, so their area stays in a band.
/// </summary>
public static class AnswerBandPlanner
{
    /// <summary>Printed-pass lines at or above this confidence are treated as the booklet's printed text.</summary>
    public const decimal DefaultPrintedConfidence = 0.75m;

    /// <summary>Strips shorter than this (in pixels) are spacing between printed lines, not answer space.</summary>
    public const int DefaultMinimumBandHeight = 24;

    public static IReadOnlyList<PrintedLineBox> Printed(IReadOnlyList<PrintedLineBox> lines, decimal printedConfidence = DefaultPrintedConfidence)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return lines.Where(line => !string.IsNullOrWhiteSpace(line.Text) && line.Confidence >= printedConfidence && line.Bottom > line.Top)
            .OrderBy(line => line.Top).ThenBy(line => line.Bottom).ToList();
    }

    public static IReadOnlyList<AnswerBand> Plan(IReadOnlyList<PrintedLineBox> lines, int pageHeight,
        decimal printedConfidence = DefaultPrintedConfidence, int minimumBandHeight = DefaultMinimumBandHeight)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageHeight);

        var bands = new List<AnswerBand>();
        var cursor = 0;

        foreach (var line in Printed(lines, printedConfidence))
        {
            var top = Math.Clamp(line.Top, 0, pageHeight);

            if (top - cursor >= minimumBandHeight)
            {
                bands.Add(new AnswerBand(cursor, top));
            }

            cursor = Math.Max(cursor, Math.Clamp(line.Bottom, 0, pageHeight));
        }

        if (pageHeight - cursor >= minimumBandHeight)
        {
            bands.Add(new AnswerBand(cursor, pageHeight));
        }

        return bands;
    }

    /// <summary>
    /// The page's lines top to bottom: confident printed lines from the printed pass, plus handwriting-pass lines whose
    /// vertical centre falls inside an answer band. Handwriting-pass lines over printed text are dropped, because the
    /// printed pass reads those better.
    /// </summary>
    public static IReadOnlyList<PrintedLineBox> Merge(IReadOnlyList<PrintedLineBox> printed, IReadOnlyList<HandwrittenLineBox> written,
        IReadOnlyList<AnswerBand> bands, decimal printedConfidence = DefaultPrintedConfidence)
    {
        ArgumentNullException.ThrowIfNull(printed);
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(bands);

        var lines = Printed(printed, printedConfidence).Select(line => (line.Top, Left: 0, Line: line)).ToList();

        foreach (var line in written)
        {
            var centre = (line.Top + line.Bottom) / 2;

            if (!string.IsNullOrWhiteSpace(line.Text) && bands.Any(band => centre >= band.Top && centre < band.Bottom))
            {
                lines.Add((line.Top, line.Left, new PrintedLineBox(line.Text, line.Confidence, line.Top, line.Bottom)));
            }
        }

        return lines.OrderBy(item => item.Top).ThenBy(item => item.Left).Select(item => item.Line).ToList();
    }
}
