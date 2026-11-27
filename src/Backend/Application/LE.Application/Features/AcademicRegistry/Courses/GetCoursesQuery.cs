using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Courses;

public sealed record GetCoursesQuery(int Page, int PageSize, string? Search, Guid? DepartmentId)
    : IRequest<AppResponse<AcademicPage<CourseResponse>>>, ICachableRequest
{
    public string CacheGroup => AcademicRegistryCache.Group;
    public string Discriminator => "courses:" + CacheKeys.Discriminator(new { Page, PageSize, Search, DepartmentId });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
