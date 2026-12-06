using System;
using System.Collections.Generic;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Tenants.Queries;

public record GetAllTenantsQuery : IRequest<AppResponse<List<TenantResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Operator configuration must reflect approvals and entitlement edits immediately.";
}
