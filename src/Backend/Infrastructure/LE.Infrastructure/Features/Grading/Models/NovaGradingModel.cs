using System.Text.Json;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Amazon.Runtime;
using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Aws;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>
/// Amazon Nova on Bedrock through the Converse API. Nova has no structured-output format, so the output schema is a
/// tool the model must call; the tool input is the grading JSON. The response is validated by the caller.
/// </summary>
internal sealed class NovaGradingModel(IOptions<GradingSettings> options, IAwsServiceClientFactory clients) : IGradingModel
{
    public const string ToolName = "record_grades";

    public string Provider => nameof(GradingProvider.BedrockNova);

    public string Model => GradingModelRouter.ModelFor(options.Value, GradingProvider.BedrockNova);

    public async Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value;

        if (!settings.BedrockNova.IsConfigured)
        {
            throw new GradingModelException(GradingFailureKind.Configuration, "Bedrock Nova is not enabled or has no region.");
        }

        var client = clients.CreateBedrockRuntime(settings.BedrockNova.Region);
        ConverseResponse response;

        try
        {
            response = await client.ConverseAsync(Build(Model, settings, request), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Map(exception) is { } mapped)
        {
            throw mapped;
        }
        finally
        {
            client.Dispose();
        }

        var input = (long)(response.Usage?.InputTokens ?? 0);
        var output = (long)(response.Usage?.OutputTokens ?? 0);
        var requestId = response.ResponseMetadata?.RequestId;
        var stop = response.StopReason?.Value;

        if (string.Equals(stop, "content_filtered", StringComparison.OrdinalIgnoreCase)
            || string.Equals(stop, "guardrail_intervened", StringComparison.OrdinalIgnoreCase))
        {
            return new GradingModelResult(GradingModelOutcome.Refused, null, requestId, input, output, stop);
        }

        var content = response.Output?.Message?.Content ?? [];
        var tool = content.FirstOrDefault(block => block.ToolUse is not null && string.Equals(block.ToolUse.Name, ToolName, StringComparison.Ordinal))?.ToolUse;
        var json = tool is not null ? BedrockDocuments.ToJson(tool.Input) : string.Concat(content.Where(block => block.Text is not null).Select(block => block.Text));

        if (string.Equals(stop, "max_tokens", StringComparison.OrdinalIgnoreCase))
        {
            return new GradingModelResult(GradingModelOutcome.Truncated, json, requestId, input, output, "The output limit was reached.");
        }

        return new GradingModelResult(GradingModelOutcome.Completed, json, requestId, input, output, null);
    }

    internal static ConverseRequest Build(string model, GradingSettings settings, GradingModelRequest request)
    {
        var content = new List<ContentBlock> { new() { Text = request.Prompt.Instructions } };

        foreach (var page in request.Pages.OrderBy(page => page.PageNumber))
        {
            content.Add(new ContentBlock { Text = $"Page {page.PageNumber}" });
            content.Add(new ContentBlock
            {
                Image = new ImageBlock { Format = ImageFormat.Png, Source = new ImageSource { Bytes = new MemoryStream(page.Png.ToArray()) } }
            });
        }

        content.Add(new ContentBlock { Text = $"Record the result by calling the {ToolName} tool exactly once." });
        using var schema = JsonDocument.Parse(request.Prompt.Schema);

        return new ConverseRequest
        {
            ModelId = model,
            System = [new SystemContentBlock { Text = request.Prompt.System }],
            Messages = [new Message { Role = ConversationRole.User, Content = content }],
            InferenceConfig = new InferenceConfiguration { MaxTokens = Math.Min(settings.MaxTokens, 10_000), Temperature = 0 },
            ToolConfig = new ToolConfiguration
            {
                Tools =
                [
                    new Tool
                    {
                        ToolSpec = new ToolSpecification
                        {
                            Name = ToolName,
                            Description = "Records what the student wrote and the rubric scores for every target.",
                            InputSchema = new ToolInputSchema { Json = BedrockDocuments.FromJson(schema.RootElement) }
                        }
                    }
                ],
                ToolChoice = new ToolChoice { Tool = new SpecificToolChoice { Name = ToolName } }
            }
        };
    }

    internal static GradingModelException? Map(Exception exception)
    {
        return exception switch
        {
            GradingModelException or OperationCanceledException => null,
            ThrottlingException or ServiceQuotaExceededException => new GradingModelException(GradingFailureKind.Transient,
                "Amazon Bedrock is throttling requests.", exception)
            {
                IsNotCharged = true
            },
            ServiceUnavailableException or InternalServerException or ModelTimeoutException or ModelNotReadyException or ModelErrorException
                or HttpRequestException => new GradingModelException(GradingFailureKind.Transient, "Amazon Bedrock is unavailable.", exception),
            AccessDeniedException => new GradingModelException(GradingFailureKind.Access,
                "Amazon Bedrock denied access. Check the IAM policy and that the model is available to this account.", exception),
            ResourceNotFoundException => new GradingModelException(GradingFailureKind.Configuration,
                "The configured Nova model or inference profile was not found in this region.", exception),
            ValidationException => new GradingModelException(GradingFailureKind.Configuration, "Amazon Bedrock rejected the grading request.", exception),
            AmazonServiceException { StatusCode: System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.Unauthorized } =>
                new GradingModelException(GradingFailureKind.Access, "Amazon Bedrock rejected the credentials.", exception),
            AmazonServiceException => new GradingModelException(GradingFailureKind.Transient, "The Amazon Bedrock call failed.", exception),
            AmazonClientException => new GradingModelException(GradingFailureKind.Configuration,
                "AWS credentials were not found. Configure an IAM role or the AWS environment variables.", exception),
            _ => null
        };
    }
}
