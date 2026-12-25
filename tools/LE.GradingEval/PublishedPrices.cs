using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Infrastructure.Features.ControlPlane.Billing;
using LE.Persistence.Features.ControlPlane.DataContext;

namespace LE.GradingEval;

/// <summary>The published provider prices, without a database. The tool's own calls are not recorded in the usage ledger.</summary>
internal sealed class PublishedPrices : IProviderPriceBook
{
    public Task<ProviderPrice?> FindAsync(string provider, string model, string unit, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var key = ProviderPriceKeys.Normalize(provider);
        var prices = PublishedProviderPrices.All.Where(price => string.Equals(price.Provider, key, StringComparison.Ordinal)
            && string.Equals(price.Unit, unit, StringComparison.Ordinal) && price.EffectiveFrom <= at).ToList();

        return Task.FromResult(ProviderPriceBook.Choose(prices, ProviderPriceKeys.Candidates(model)));
    }
}
