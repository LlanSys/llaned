using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Terms;

public sealed record GetTermsQuery(int Page, int PageSize, string? Search, string? Status)
    : IRequest<AppResponse<AcademicPage<TermResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "terms:" + CacheKeys.Discriminator(new { Page, PageSize, Search, Status });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
