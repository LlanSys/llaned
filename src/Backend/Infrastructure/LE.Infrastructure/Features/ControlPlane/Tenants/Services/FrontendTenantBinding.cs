using Microsoft.AspNetCore.Http;
using LE.Application.Features.ControlPlane.Tenants.Contracts;
using LE.Infrastructure.Middleware;
namespace LE.Infrastructure.Features.ControlPlane.Tenants.Services;

internal sealed class FrontendTenantBinding(IHttpContextAccessor accessor) : IFrontendTenantBinding
{
    public Guid? TenantId => accessor.HttpContext?.Items[TenantResolutionMiddleware.FrontendTenantItem] as Guid?;
}
