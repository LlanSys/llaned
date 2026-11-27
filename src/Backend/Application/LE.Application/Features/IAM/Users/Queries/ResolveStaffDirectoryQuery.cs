using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Queries;

/// <summary>Resolves identifiers to directory entries; identifiers outside the current workspace are ignored.</summary>
public sealed record ResolveStaffDirectoryQuery(IReadOnlyList<string> Ids) : IRequest<AppResponse<IReadOnlyList<DirectoryUserResponse>>>, ICachableRequest
{
    public string CacheGroup => "iam-directory";
    public string Discriminator => CacheKeys.Discriminator(new { Ids });
    public string? CacheUserId => null;
    public bool IsVersioned => true;

    // Account activation changes must show at once, so directory reads always query IAM.
    public bool BypassCache => true;
}
