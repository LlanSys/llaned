using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading;

/// <summary>Exposes the Grading section to the application layer: review policy, cost limits, prices and estimates.</summary>
internal sealed class GradingConfiguration(IOptions<GradingSettings> options) : IGradingConfiguration
{
    private static readonly string[] RoutingPrefixes = ["global.", "us.", "eu.", "apac.", "jp.", "au."];

    public GradingPolicy Policy => new(options.Value.ReviewThreshold, options.Value.ReviewDiagrams, options.Value.SkipModelForTypedObjective);

    public decimal? MaxRunCostUsd => options.Value.MaxRunCostUsd > 0 ? options.Value.MaxRunCostUsd : null;

    public decimal? MonthlyBudgetUsd => options.Value.MonthlyBudgetUsd > 0 ? options.Value.MonthlyBudgetUsd : null;

    public ModelPrice PriceFor(string model)
    {
        var settings = options.Value;
        var trimmed = model?.Trim() ?? string.Empty;
        var price = settings.PricePerMTok.GetValueOrDefault(trimmed) ?? settings.PricePerMTok.GetValueOrDefault(PriceKey(trimmed)) ?? settings.DefaultPrice;
        return new ModelPrice(price.InputPerMillion, price.OutputPerMillion);
    }

    /// <summary>
    /// The configuration key for a model's price. Configuration keys cannot contain ':' (it separates sections), so
    /// Bedrock IDs such as us.amazon.nova-2-lite-v1:0 are priced as amazon.nova-2-lite-v1: the version suffix and the
    /// cross-region routing prefix are dropped (routing does not change the per-token price).
    /// </summary>
    internal static string PriceKey(string model)
    {
        var key = model.Split(':')[0];
        var prefix = RoutingPrefixes.FirstOrDefault(prefix => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return prefix is null ? key : key[prefix.Length..];
    }

    public (long Input, long Output) EstimateTokens(int pages)
    {
        var settings = options.Value;
        return ((long)Math.Max(1, pages) * settings.EstimatedTokensPerPage + settings.EstimatedPromptTokens, settings.EstimatedOutputTokens);
    }
}
