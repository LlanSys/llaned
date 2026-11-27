using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Departments;

public sealed record UpdateDepartmentCommand(Guid Id, DepartmentRequest Request) : IRequest<AppResponse<DepartmentResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
