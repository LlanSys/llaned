using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Terms;

public sealed record UpdateTermCommand(Guid Id, TermRequest Request) : IRequest<AppResponse<TermResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
