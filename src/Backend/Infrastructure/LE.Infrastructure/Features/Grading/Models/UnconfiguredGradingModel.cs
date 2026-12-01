using LE.Application.Features.Grading.Contracts;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Auto found no enabled and configured provider. Grading fails fast with a clear message and never retries.</summary>
internal sealed class UnconfiguredGradingModel : IGradingModel
{
    public string Provider => "None";

    public string Model => "none";

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        throw new GradingModelException(GradingFailureKind.Configuration,
            "No grading provider is configured. Enable Bedrock Claude, Bedrock Nova, Foundry Claude or the Anthropic API, or set Grading:Provider.");
    }
}
