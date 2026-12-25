using LE.Application.Features.Grading.Common;

namespace LE.Application.Features.Grading.Contracts;

/// <summary>Grading settings the application layer needs: review policy, cost limits, prices and token estimates.</summary>
public interface IGradingConfiguration
{
    GradingPolicy Policy
    {
        get;
    }

    /// <summary>The most one run may cost, in US dollars; null when unlimited.</summary>
    decimal? MaxRunCostUsd
    {
        get;
    }

    /// <summary>The most one workspace may spend on grading in a calendar month (UTC), in US dollars; null when unlimited.</summary>
    decimal? MonthlyBudgetUsd
    {
        get;
    }

    /// <summary>
    /// The current price from the platform's provider prices; the configured default when the model has none, so the cost
    /// limits still work.
    /// </summary>
    Task<ModelPrice> PriceForAsync(string provider, string model, CancellationToken cancellationToken);

    /// <summary>Estimated input and output tokens for grading a script with the given number of pages.</summary>
    (long Input, long Output) EstimateTokens(int pages);
}
