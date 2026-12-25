using System.Text.Json;
using Amazon.Runtime;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>
/// One Messages API call shared by the three Claude providers: the system prompt, the instructions, each page as a
/// labelled base64 PNG, structured output through output_config.format, and an explicit effort (thinking stays on
/// and no assistant prefill is sent). The stop reason is always checked; a refusal is reported, never parsed.
/// </summary>
internal static class ClaudeGradingCall
{
    public static async Task<GradingModelResult> SendAsync(
        IAnthropicClient client,
        string model,
        GradingSettings settings,
        GradingModelRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(request);
        var parameters = Build(model, settings, request);
        Message message;

        try
        {
            message = await client.Messages.Create(parameters, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (Map(exception) is { } mapped)
        {
            throw mapped;
        }

        var input = message.Usage.InputTokens + (message.Usage.CacheCreationInputTokens ?? 0) + (message.Usage.CacheReadInputTokens ?? 0);
        var output = message.Usage.OutputTokens;
        var stop = message.StopReason?.Raw();

        if (string.Equals(stop, "refusal", StringComparison.OrdinalIgnoreCase))
        {
            var category = message.StopDetails?.Category?.Raw();
            return new GradingModelResult(GradingModelOutcome.Refused, null, message.ID, input, output,
                string.IsNullOrWhiteSpace(category) ? "refusal" : category);
        }

        var text = string.Concat(message.Content.Select(block => block.Value).OfType<TextBlock>().Select(block => block.Text));

        if (string.Equals(stop, "max_tokens", StringComparison.OrdinalIgnoreCase))
        {
            return new GradingModelResult(GradingModelOutcome.Truncated, text, message.ID, input, output, "The output limit was reached.");
        }

        return new GradingModelResult(GradingModelOutcome.Completed, text, message.ID, input, output, null);
    }

    internal static MessageCreateParams Build(string model, GradingSettings settings, GradingModelRequest request)
    {
        var content = new List<ContentBlockParam> { new TextBlockParam { Text = request.Prompt.Instructions } };

        foreach (var page in request.Pages.OrderBy(page => page.PageNumber))
        {
            content.Add(new TextBlockParam { Text = $"Page {page.PageNumber}" });
            content.Add(new ImageBlockParam
            {
                Source = new Base64ImageSource { Data = Convert.ToBase64String(page.Png.Span), MediaType = MediaType.ImagePng }
            });
        }

        using var schema = JsonDocument.Parse(request.Prompt.Schema);
        return new MessageCreateParams
        {
            Model = model,
            MaxTokens = settings.MaxTokens,
            System = request.Prompt.System,
            Messages = [new UserMessageParam { Content = content }],
            OutputConfig = new OutputConfig
            {
                Effort = ParseEffort(settings.Effort),
                Format = new JsonOutputFormat
                {
                    Schema = schema.RootElement.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.Clone())
                }
            }
        };
    }

    internal static Effort ParseEffort(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "low" => Effort.Low,
            "medium" => Effort.Medium,
            "high" => Effort.High,
            "xhigh" => Effort.Xhigh,
            "max" => Effort.Max,
            _ => throw new InvalidOperationException($"Grading:Effort '{value}' is not supported. Supported values: low, medium, high, xhigh, max.")
        };
    }

    /// <summary>Rate limits, overload, 5xx and network faults retry; credentials, access and request errors do not.</summary>
    internal static GradingModelException? Map(Exception exception)
    {
        return exception switch
        {
            GradingModelException => null,
            OperationCanceledException => null,
            AnthropicRateLimitException => new GradingModelException(GradingFailureKind.Transient, "The model provider is rate limiting requests.", exception)
            {
                IsNotCharged = true
            },
            AnthropicOverloadedException or Anthropic5xxException or AnthropicServiceUnavailableException or AnthropicGatewayTimeoutException
                or AnthropicRequestTimeoutException or AnthropicIOException or HttpRequestException =>
                new GradingModelException(GradingFailureKind.Transient, "The model provider is unavailable.", exception),
            AnthropicUnauthorizedException or AnthropicForbiddenException or AnthropicPaymentRequiredException =>
                new GradingModelException(GradingFailureKind.Access,
                    "The model provider rejected the credentials or this account has no access to the model.", exception),
            AnthropicNotFoundException => new GradingModelException(GradingFailureKind.Configuration,
                "The configured model was not found for this provider or region.", exception),
            Anthropic4xxException => new GradingModelException(GradingFailureKind.Configuration,
                "The model provider rejected the grading request.", exception),
            AmazonClientException => new GradingModelException(GradingFailureKind.Configuration,
                "AWS credentials were not found. Configure an IAM role or the AWS environment variables.", exception),
            AnthropicException => new GradingModelException(GradingFailureKind.Transient, "The model provider call failed.", exception),
            _ => null
        };
    }
}
