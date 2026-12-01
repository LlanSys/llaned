using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Claude on Microsoft Foundry with the configured resource and key.</summary>
internal sealed class FoundryClaudeGradingModel(IOptions<GradingSettings> options, IClaudeClientFactory clients) : IGradingModel
{
    public string Provider => nameof(GradingProvider.FoundryClaude);

    public string Model => GradingModelRouter.ModelFor(options.Value, GradingProvider.FoundryClaude);

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (!settings.FoundryClaude.IsConfigured)
        {
            throw new GradingModelException(GradingFailureKind.Configuration, "Foundry Claude is not enabled or has no resource and key.");
        }

        return ClaudeGradingCall.SendAsync(clients.CreateFoundry(settings.FoundryClaude), Model, settings, request, cancellationToken);
    }
}
