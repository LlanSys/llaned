using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LE.Application.Features.ControlPlane.Tenants.Commands;

public sealed record SaveTenantFrontendAddressCommand(Guid Id, SaveTenantFrontendAddressRequest Request) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("tenants")];
}
