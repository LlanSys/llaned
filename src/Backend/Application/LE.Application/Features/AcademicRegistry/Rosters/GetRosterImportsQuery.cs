using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Rosters;

public sealed record GetRosterImportsQuery(Guid OfferingId)
    : IRequest<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "roster-imports:" + OfferingId.ToString("N");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
