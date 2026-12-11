using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

/// <summary>Approves a role for, or withdraws it from, lecturers a registrar invites.</summary>
public sealed record SetRoleForInvitedLecturersCommand(string RoleId, bool Given)
    : IRequest<AppResponse<AdminRoleListResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [];

    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-admin")];
}
