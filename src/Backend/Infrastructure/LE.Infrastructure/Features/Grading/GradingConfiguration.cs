using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading;

/// <summary>Exposes the Grading section to the application layer: review policy, cost limits, prices and estimates.</summary>
internal sealed class GradingConfiguration(IOptions<GradingSettings> options) : IGradingConfiguration
{
    public GradingPolicy Policy => new(options.Value.ReviewThreshold, options.Value.ReviewDiagrams, options.Value.SkipModelForTypedObjective);

    public decimal? MaxRunCostUsd => options.Value.MaxRunCostUsd > 0 ? options.Value.MaxRunCostUsd : null;

    public decimal? MonthlyBudgetUsd => options.Value.MonthlyBudgetUsd > 0 ? options.Value.MonthlyBudgetUsd : null;

    public ModelPrice PriceFor(string model)
    {
        var settings = options.Value;
        var price = settings.PricePerMTok.GetValueOrDefault(model?.Trim() ?? string.Empty) ?? settings.DefaultPrice;
        return new ModelPrice(price.InputPerMillion, price.OutputPerMillion);
    }

    public (long Input, long Output) EstimateTokens(int pages)
    {
        var settings = options.Value;
        return ((long)Math.Max(1, pages) * settings.EstimatedTokensPerPage + settings.EstimatedPromptTokens, settings.EstimatedOutputTokens);
    }
}
