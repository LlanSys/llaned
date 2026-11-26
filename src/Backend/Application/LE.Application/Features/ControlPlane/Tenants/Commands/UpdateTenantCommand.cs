using LE.Application.Contracts.Interfaces.Common;
using System.Collections.Generic;
using System; using LE.SharedKernel.Dtos.Common; using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos; using MediatR;  using LE.Application.Contracts.Interfaces.Common; using System.Collections.Generic;  namespace LE.Application.Features.ControlPlane.Tenants.Commands;  public record UpdateTenantCommand(Guid Id, UpdateTenantRequest Request) : IRequest<AppResponse<TenantResponse>>, ICacheInvalidatorRequest {     public IEnumerable<string> CacheGroups => ["tenants"];     public string? CacheUserId => null; }
