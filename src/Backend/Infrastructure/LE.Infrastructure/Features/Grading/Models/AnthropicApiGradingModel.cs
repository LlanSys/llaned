using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Claude through the Anthropic API. Off until enabled with a key from a secret store.</summary>
internal sealed class AnthropicApiGradingModel(IOptions<GradingSettings> options, IClaudeClientFactory clients) : IGradingModel
{
    public string Provider => nameof(GradingProvider.AnthropicApi);

    public string Model => GradingModelRouter.ModelFor(options.Value, GradingProvider.AnthropicApi);

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (!settings.AnthropicApi.IsConfigured)
        {
            throw new GradingModelException(GradingFailureKind.Configuration, "The Anthropic API is not enabled or has no key.");
        }

        return ClaudeGradingCall.SendAsync(clients.CreateAnthropicApi(settings.AnthropicApi), Model, settings, request, cancellationToken);
    }
}
