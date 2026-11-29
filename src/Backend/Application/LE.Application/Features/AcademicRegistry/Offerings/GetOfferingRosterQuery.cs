using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>Named AcademicRegistry operation for other contexts: the offering's actively enrolled students.</summary>
public sealed record GetOfferingRosterQuery(Guid OfferingId)
    : IRequest<AppResponse<IReadOnlyList<RosterStudentResponse>>>, ICachableRequest
{
    public string CacheGroup => "academic-registry";
    public string Discriminator => "offering-roster:" + OfferingId.ToString("N");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
