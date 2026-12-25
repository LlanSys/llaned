using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>Reads prices from the platform database, so a price change needs no restart.</summary>
internal sealed class ProviderPriceBook(IServiceScopeFactory scopes) : IProviderPriceBook
{
    public async Task<ProviderPrice?> FindAsync(string provider, string model, string unit, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        return await FindAsync(scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>(), provider, model, unit, at, cancellationToken)
            .ConfigureAwait(false);
    }

    internal static async Task<ProviderPrice?> FindAsync(
        IControlPlaneUnitOfWork work,
        string provider,
        string model,
        string unit,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        var providerKey = ProviderPriceKeys.Normalize(provider);
        var models = ProviderPriceKeys.Candidates(model);
        var prices = await work.ProviderPrices.ListAsync(query => query
            .Where(price => price.Provider == providerKey && price.Unit == unit && models.Contains(price.Model) && price.EffectiveFrom <= at),
            cancellationToken).ConfigureAwait(false);

        return Choose(prices, models);
    }

    /// <summary>The most specific model wins; a newer price for the general model never replaces it.</summary>
    internal static ProviderPrice? Choose(IReadOnlyCollection<ProviderPrice> prices, IReadOnlyList<string> models)
    {
        return models
            .Select(key => prices.Where(price => string.Equals(price.Model, key, StringComparison.Ordinal)).MaxBy(price => price.EffectiveFrom))
            .FirstOrDefault(price => price is not null);
    }
}
