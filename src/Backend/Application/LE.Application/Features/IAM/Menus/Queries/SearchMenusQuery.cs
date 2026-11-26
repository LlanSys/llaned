using System.Collections.ObjectModel;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Menus.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.Menus.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Menus.Queries;


public sealed record SearchMenusQuery(MenuSearchRequest SearchRequest, string UserId)
    : IRequest<AppResponse<PagedResponse<MenuResponse, Guid>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "menus";
    public string Discriminator => CacheKeys.Discriminator(SearchRequest);
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
