using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Claude on Amazon Bedrock through the Mantle Messages endpoint in the configured region.</summary>
internal sealed class BedrockClaudeGradingModel(IOptions<GradingSettings> options, IClaudeClientFactory clients) : IGradingModel
{
    public string Provider => nameof(GradingProvider.BedrockClaude);

    public string Model => GradingModelRouter.ModelFor(options.Value, GradingProvider.BedrockClaude);

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (!settings.BedrockClaude.IsConfigured)
        {
            throw new GradingModelException(GradingFailureKind.Configuration, "Bedrock Claude is not enabled or has no region.");
        }

        return ClaudeGradingCall.SendAsync(clients.CreateBedrockMantle(settings.BedrockClaude), Model, settings, request, cancellationToken);
    }
}
