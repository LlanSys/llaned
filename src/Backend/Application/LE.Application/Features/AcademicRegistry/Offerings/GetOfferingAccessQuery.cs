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
    : IRequest<AppResponse<IReadOnlyList<OfferingAccessResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering access decides what a lecturer may open, so it must follow role and assignment changes immediately.";
}
