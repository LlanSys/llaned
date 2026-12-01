using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>
/// Chooses the grading model once from Grading:Provider. Auto takes the first enabled and configured provider in the
/// order Bedrock Claude, Bedrock Nova, Foundry Claude, Anthropic API; with none, grading fails fast.
/// </summary>
internal sealed class GradingModelRouter(
    IOptions<GradingSettings> options,
    FakeGradingModel fake,
    AnthropicApiGradingModel anthropicApi,
    BedrockClaudeGradingModel bedrockClaude,
    NovaGradingModel bedrockNova,
    FoundryClaudeGradingModel foundryClaude) : IGradingModel
{
    private readonly IGradingModel _model = Resolve(options.Value) switch
    {
        GradingProvider.Fake => fake,
        GradingProvider.AnthropicApi => anthropicApi,
        GradingProvider.BedrockClaude => bedrockClaude,
        GradingProvider.BedrockNova => bedrockNova,
        GradingProvider.FoundryClaude => foundryClaude,
        _ => new UnconfiguredGradingModel()
    };

    public string Provider => _model.Provider;

    public string Model => _model.Model;

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        return _model.GradeAsync(request, cancellationToken);
    }

    /// <summary>The provider to use, or Auto when Auto found none configured.</summary>
    internal static GradingProvider Resolve(GradingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!Enum.TryParse<GradingProvider>(settings.Provider, true, out var provider) || !Enum.IsDefined(provider)
            || int.TryParse(settings.Provider, out _))
        {
            throw new InvalidOperationException(
                $"Grading:Provider '{settings.Provider}' is not supported. Supported values: Auto, Fake, AnthropicApi, BedrockClaude, BedrockNova, FoundryClaude.");
        }

        if (provider != GradingProvider.Auto)
        {
            return provider;
        }

        return settings.BedrockClaude.IsConfigured ? GradingProvider.BedrockClaude
            : settings.BedrockNova.IsConfigured ? GradingProvider.BedrockNova
            : settings.FoundryClaude.IsConfigured ? GradingProvider.FoundryClaude
            : settings.AnthropicApi.IsConfigured ? GradingProvider.AnthropicApi
            : GradingProvider.Auto;
    }

    /// <summary>Grading:Model when set and the provider is the one chosen, otherwise the provider's own default model.</summary>
    internal static string ModelFor(GradingSettings settings, GradingProvider provider)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var chosen = Resolve(settings) == provider && !string.IsNullOrWhiteSpace(settings.Model) ? settings.Model.Trim() : null;

        return chosen ?? provider switch
        {
            GradingProvider.AnthropicApi => settings.AnthropicApi.Model,
            GradingProvider.BedrockClaude => settings.BedrockClaude.Model,
            GradingProvider.BedrockNova => settings.BedrockNova.Model,
            GradingProvider.FoundryClaude => settings.FoundryClaude.Model,
            _ => "fake-grader"
        };
    }
}
