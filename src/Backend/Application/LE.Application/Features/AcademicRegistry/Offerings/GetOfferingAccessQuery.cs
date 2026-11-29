using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>
/// Named AcademicRegistry operation for other contexts: offering labels plus the user's lecturer role and
/// head-of-department standing. Unknown offerings are left out. Always live, never cached.
/// </summary>
public sealed record GetOfferingAccessQuery(IReadOnlyCollection<Guid> OfferingIds, string UserId)
    : IRequest<AppResponse<IReadOnlyList<OfferingAccessResponse>>>, ICachableRequest
{
    public string CacheGroup => "academic-registry";
    public string Discriminator => "offering-access:" + CacheKeys.Discriminator(new { OfferingIds, UserId });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
