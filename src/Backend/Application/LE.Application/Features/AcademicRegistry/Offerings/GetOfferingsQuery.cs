using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed record GetOfferingsQuery(int Page, int PageSize, string? Search, Guid? TermId)
    : IRequest<AppResponse<AcademicPage<OfferingResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "offerings:" + CacheKeys.Discriminator(new { Page, PageSize, Search, TermId });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
