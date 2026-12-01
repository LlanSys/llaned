using Amazon.Runtime;
using Amazon.Textract;
using Amazon.Textract.Model;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Aws;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// Amazon Textract adapter. Sends each rendered page image to DetectDocumentText (printed and handwritten lines) and
/// uses each line's confidence. Off by default; credentials come from the AWS default chain.
/// </summary>
internal sealed class TextractExtractor(IOptions<IntakeSettings> options, IAwsServiceClientFactory clients) : IScriptExtractor
{
    public string Name => "AwsTextract";

    public async Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var settings = options.Value.Extraction.AwsTextract;

        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("AWS Textract is not enabled or has no region.");
        }

        using var client = clients.CreateTextract(settings.Region);
        var lines = new List<ExtractedLine>();

        foreach (var page in input.Pages.OrderBy(page => page.PageNumber))
        {
            DetectDocumentTextResponse response;

            try
            {
                using var image = new MemoryStream(page.Png.ToArray(), writable: false);
                response = await client.DetectDocumentTextAsync(new DetectDocumentTextRequest { Document = new Document { Bytes = image } },
                    cancellationToken).ConfigureAwait(false);
            }
            catch (AmazonServiceException exception) when (exception is ThrottlingException or ProvisionedThroughputExceededException
                or InternalServerErrorException)
            {
                throw new HttpRequestException("AWS Textract is unavailable.", exception);
            }

            foreach (var block in (response.Blocks ?? []).Where(block => block.BlockType == BlockType.LINE && !string.IsNullOrWhiteSpace(block.Text)))
            {
                lines.Add(new ExtractedLine(page.PageNumber, block.Text, Math.Clamp((decimal)(block.Confidence ?? 0f) / 100m, 0m, 1m)));
            }
        }

        return new ScriptExtractionResult(Name, AnswerSegmenter.Segment(lines, input.Anchors));
    }
}
