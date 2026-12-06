using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Permissions.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Permissions.Queries;


public sealed record GetPermissionByIdQuery(Guid Id, string UserId) : IRequest<AppResponse<PermissionResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Permission administration must show the current permission definition.";
}
