using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Infrastructure.Configuration;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Records every call to a paid grading model in the usage ledger. The Fake model calls no vendor and is not recorded.</summary>
internal sealed class MeteredGradingModel(IGradingModel inner, IUsageMeter meter, IGradingConfiguration configuration) : IGradingModel
{
    public string Provider => inner.Provider;

    public string Model => inner.Model;

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsPaid(inner.Provider))
        {
            return inner.GradeAsync(request, cancellationToken);
        }

        var (input, output) = configuration.EstimateTokens(request.Pages.Count);
        return meter.MeasureAsync(new UsageCall(inner.Provider, inner.Model, UsageUnits.Token, input, output),
            token => inner.GradeAsync(request, token),
            result => new UsageReading(result.InputTokens, result.OutputTokens, result.RequestId),
            exception => exception is GradingModelException { IsNotCharged: true },
            cancellationToken);
    }

    /// <summary>True for a provider that charges. Deterministic scoring, the Fake model and a missing provider do not.</summary>
    internal static bool IsPaid(string? provider)
    {
        return Enum.TryParse<GradingProvider>(provider, true, out var parsed) && parsed is not (GradingProvider.Fake or GradingProvider.Auto);
    }
}
