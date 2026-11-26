using LE.Application.Contracts.Interfaces.Common;
using System.Collections.Generic;
using System; using LE.Application.Contracts.Interfaces.Common; using LE.SharedKernel.Dtos.Common; using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos; using MediatR;  namespace LE.Application.Features.ControlPlane.Tenants.Commands;  public record RemoveTenantModuleCommand(Guid TenantId, RemoveTenantModuleRequest Request) : IRequest<AppResponse<TenantResponse>>, ICacheInvalidatorRequest
{
    public IEnumerable<string> CacheGroups => ["tenants"];
    public string? CacheUserId => null;
}
