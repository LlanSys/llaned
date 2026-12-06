using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Menus.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Menus.Queries;


public sealed record GetMenuByIdQuery(Guid Id, string UserId) : IRequest<AppResponse<MenuResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Menu administration must show the current menu definition.";
}
