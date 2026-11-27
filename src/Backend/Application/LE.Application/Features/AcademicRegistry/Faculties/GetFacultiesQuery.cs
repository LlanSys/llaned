using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Faculties;

public sealed record GetFacultiesQuery(int Page, int PageSize, string? Search)
    : IRequest<AppResponse<AcademicPage<FacultyResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "faculties:" + CacheKeys.Discriminator(new { Page, PageSize, Search });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
