using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Rosters;

public sealed record WithdrawStudentCommand(Guid OfferingId, Guid StudentId) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
