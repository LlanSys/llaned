using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using LE.SharedKernel.Extensions;

namespace LE.Application.Features.Shared.Dashboard.QueryHandlers;


public record GetDashboardSummaryQuery(string UserId, string? RoleScope = null) : IRequest<AppResponse<DashboardSummaryResponse>>, ICachableRequest

{
    public string CacheGroup => "dashboard";
    public string Discriminator => CacheKeys.Discriminator(new { RoleScope });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}
