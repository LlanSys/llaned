using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>Reads typed scripts from the PDF's own text layer. No vendor call; every line has full confidence.</summary>
internal sealed class PdfTextExtractor : IScriptExtractor
{
    public string Name => "PdfText";

    public Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var lines = input.Pages
            .SelectMany(page => (page.TextLayer ?? string.Empty).Split('\n').Select(text => new ExtractedLine(page.PageNumber, text.Trim(), 1m)))
            .Where(line => line.Text.Length > 0)
            .ToList();

        return Task.FromResult(new ScriptExtractionResult(Name, AnswerSegmenter.Segment(lines, input.Anchors)));
    }
}
