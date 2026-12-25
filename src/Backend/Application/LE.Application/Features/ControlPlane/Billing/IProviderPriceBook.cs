using LE.Domain.Features.ControlPlane.Billing.Entities;

namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>Finds the price that applies to a provider's model at an instant.</summary>
public interface IProviderPriceBook
{
    /// <summary>Null when the model has no price; callers must not treat that as free.</summary>
    Task<ProviderPrice?> FindAsync(string provider, string model, string unit, DateTimeOffset at, CancellationToken cancellationToken);
}
