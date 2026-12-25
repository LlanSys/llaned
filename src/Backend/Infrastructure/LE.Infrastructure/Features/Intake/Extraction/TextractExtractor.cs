using System.Net;
using Amazon.Runtime;
using Amazon.Textract;
using Amazon.Textract.Model;
using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Extraction;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Aws;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// Amazon Textract adapter. Sends each rendered page image to DetectDocumentText (printed and handwritten lines) and
/// uses each line's confidence. Off by default; credentials come from the AWS default chain.
/// Each page is its own paid call and its own ledger entry, so pages read before a failure are still counted.
/// </summary>
internal sealed class TextractExtractor(IOptions<IntakeSettings> options, IAwsServiceClientFactory clients, IUsageMeter meter) : IScriptExtractor
{
    private const string Operation = "detect-document-text";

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
                response = await meter.MeasureAsync(new UsageCall(Name, Operation, UsageUnits.Page, 1),
                    token => client.DetectDocumentTextAsync(new DetectDocumentTextRequest { Document = new Document { Bytes = image } }, token),
                    result => new UsageReading(1, 0, result.ResponseMetadata?.RequestId),
                    exception => exception is AmazonServiceException { StatusCode: >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError },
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
