using Anthropic;
using Anthropic.Bedrock;
using Anthropic.Foundry;
using LE.Infrastructure.Configuration;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>
/// Anthropic SDK clients: the first-party client with the configured key, the Bedrock Mantle client signed with the
/// AWS default credential chain in the configured region, and the Foundry client with the resource and key.
/// </summary>
internal sealed class ClaudeClientFactory : IClaudeClientFactory
{
    public IAnthropicClient CreateAnthropicApi(AnthropicApiGradingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new AnthropicClient { ApiKey = settings.ApiKey };
    }

    public IAnthropicClient CreateBedrockMantle(BedrockClaudeGradingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new AnthropicBedrockMantleClient(new MantleAwsClientOptions { AwsRegion = settings.Region });
    }

    public IAnthropicClient CreateFoundry(FoundryClaudeGradingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new AnthropicFoundryClient(new AnthropicFoundryApiKeyCredentials(settings.ApiKey, settings.Resource));
    }
}
