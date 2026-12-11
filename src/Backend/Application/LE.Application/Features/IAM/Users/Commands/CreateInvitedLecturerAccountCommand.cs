using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

/// <summary>
/// Creates the staff account for a lecturer a registrar invites, with the roles an administrator approved for invited
/// lecturers. The account has no password and an unconfirmed email until the person accepts the invitation. Returns the
/// new account's identifier; refuses students and existing accounts with a <c>LecturerInvitationErrors</c> code.
/// </summary>
public sealed record CreateInvitedLecturerAccountCommand(string FirstName, string LastName, string Email)
    : IRequest<AppResponse<string>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [];

    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-admin")];
}
