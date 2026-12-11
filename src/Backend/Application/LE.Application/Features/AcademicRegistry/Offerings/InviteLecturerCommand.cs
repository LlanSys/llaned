using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>
/// A registrar invites someone without an account as a lecturer: IAM creates the staff account with the roles an
/// administrator approved, the person is added to the offering, and the invitation email goes out.
/// </summary>
public sealed record InviteLecturerCommand(Guid OfferingId, InviteLecturerRequest Request)
    : IRequest<AppResponse<OfferingDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AcademicRegistryCache.Invalidation;
}
