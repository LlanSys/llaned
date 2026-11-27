using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Faculties;

public sealed record UpdateFacultyCommand(Guid Id, FacultyRequest Request) : IRequest<AppResponse<FacultyResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
