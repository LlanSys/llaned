using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Departments;

public sealed record GetDepartmentsQuery(int Page, int PageSize, string? Search, Guid? FacultyId)
    : IRequest<AppResponse<AcademicPage<DepartmentResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "departments:" + CacheKeys.Discriminator(new { Page, PageSize, Search, FacultyId });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
