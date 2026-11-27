using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed record GetOfferingQuery(Guid OfferingId) : IRequest<AppResponse<OfferingDetailResponse>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "offering:" + OfferingId.ToString("N");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
