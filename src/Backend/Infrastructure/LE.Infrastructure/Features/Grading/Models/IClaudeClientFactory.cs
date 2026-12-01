using Anthropic;
using LE.Infrastructure.Configuration;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Creates the Claude client for each provider. Tests substitute clients that talk to a fake HTTP handler.</summary>
internal interface IClaudeClientFactory
{
    IAnthropicClient CreateAnthropicApi(AnthropicApiGradingSettings settings);

    IAnthropicClient CreateBedrockMantle(BedrockClaudeGradingSettings settings);

    IAnthropicClient CreateFoundry(FoundryClaudeGradingSettings settings);
}
