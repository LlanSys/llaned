using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Grading.Models;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading;

/// <summary>
/// Exposes the Grading section to the application layer: review policy, cost limits and estimates. Prices come from the
/// platform's provider prices, the same ones the usage ledger records.
/// </summary>
internal sealed class GradingConfiguration(IOptions<GradingSettings> options, IProviderPriceBook prices, TimeProvider clock) : IGradingConfiguration
{
    private const decimal Million = 1_000_000m;

    public GradingPolicy Policy => new(options.Value.ReviewThreshold, options.Value.ReviewDiagrams, options.Value.SkipModelForTypedObjective);

    public decimal? MaxRunCostUsd => options.Value.MaxRunCostUsd > 0 ? options.Value.MaxRunCostUsd : null;

    public decimal? MonthlyBudgetUsd => options.Value.MonthlyBudgetUsd > 0 ? options.Value.MonthlyBudgetUsd : null;

    public async Task<ModelPrice> PriceForAsync(string provider, string model, CancellationToken cancellationToken)
    {
        var price = await prices.FindAsync(provider, model, UsageUnits.Token, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);

        // The cost limits are in US dollars, so a price in another currency cannot be used for them.
        if (price is not null && string.Equals(price.Currency, "USD", StringComparison.Ordinal))
        {
            return new ModelPrice(price.InputPrice * Million / price.PerQuantity, price.OutputPrice * Million / price.PerQuantity);
        }

        var fallback = options.Value.DefaultPrice;
        return MeteredGradingModel.IsPaid(provider) ? new ModelPrice(fallback.InputPerMillion, fallback.OutputPerMillion) : new ModelPrice(0m, 0m);
    }

    public (long Input, long Output) EstimateTokens(int pages)
    {
        var settings = options.Value;
        return ((long)Math.Max(1, pages) * settings.EstimatedTokensPerPage + settings.EstimatedPromptTokens, settings.EstimatedOutputTokens);
    }
}
