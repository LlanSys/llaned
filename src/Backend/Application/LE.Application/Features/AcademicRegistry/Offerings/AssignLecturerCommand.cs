using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed record AssignLecturerCommand(Guid OfferingId, AssignLecturerRequest Request)
    : IRequest<AppResponse<OfferingDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
