using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Rosters;

public sealed record GetRosterQuery(Guid OfferingId, int Page, int PageSize, string? Search, string? Status)
    : IRequest<AppResponse<AcademicPage<RosterEntryResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "roster:" + CacheKeys.Discriminator(new { OfferingId, Page, PageSize, Search, Status });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
