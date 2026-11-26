using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;

namespace LE.Tests.Architecture.Features.BoundaryProbe;

internal static class ForeignRepositoryProbe
{
    internal static object? Resolve(IServiceProvider services)
    {
        return services.GetService(typeof(ITenantRepository));
    }
}
