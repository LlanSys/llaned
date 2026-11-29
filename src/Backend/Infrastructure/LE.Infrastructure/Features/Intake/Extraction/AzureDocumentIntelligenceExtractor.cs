using Azure;
using Azure.AI.DocumentIntelligence;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// Azure AI Document Intelligence adapter (prebuilt-read). Sends the original PDF and uses each line's lowest word
/// confidence. Off by default; the endpoint and key come only from configuration.
/// </summary>
internal sealed class AzureDocumentIntelligenceExtractor(IOptions<IntakeSettings> options) : IScriptExtractor
{
    public string Name => "AzureDocumentIntelligence";

    public async Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var settings = options.Value.Extraction.AzureDocumentIntelligence;

        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("Azure Document Intelligence is not enabled or configured.");
        }

        var client = new DocumentIntelligenceClient(new Uri(settings.Endpoint), new AzureKeyCredential(settings.Key));
        var operation = await client.AnalyzeDocumentAsync(WaitUntil.Completed,
            new AnalyzeDocumentOptions(settings.ModelId, BinaryData.FromBytes(input.Pdf)), cancellationToken).ConfigureAwait(false);

        var lines = new List<ExtractedLine>();

        foreach (var page in operation.Value.Pages)
        {
            var words = page.Words ?? [];

            foreach (var line in page.Lines ?? [])
            {
                var confidences = words.Where(word => line.Spans.Any(span => word.Span.Offset >= span.Offset
                    && word.Span.Offset + word.Span.Length <= span.Offset + span.Length)).Select(word => word.Confidence).ToList();

                var confidence = confidences.Count == 0 ? 0f : confidences.Min();
                lines.Add(new ExtractedLine(page.PageNumber, line.Content, (decimal)Math.Clamp(confidence, 0f, 1f)));
            }
        }

        return new ScriptExtractionResult(Name, AnswerSegmenter.Segment(lines, input.Anchors));
    }
}
