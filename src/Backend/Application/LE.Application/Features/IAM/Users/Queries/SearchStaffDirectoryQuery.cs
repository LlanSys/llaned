using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Queries;

/// <summary>Searches active human accounts in the current workspace. The tenant comes from the request context.</summary>
public sealed record SearchStaffDirectoryQuery(string? Search, int Take) : IRequest<AppResponse<IReadOnlyList<DirectoryUserResponse>>>, ICachableRequest
{
    public string CacheGroup => "iam-directory";
    public string Discriminator => CacheKeys.Discriminator(new { Search, Take });
    public string? CacheUserId => null;
    public bool IsVersioned => true;

    // Account activation changes must show at once, so directory reads always query IAM.
    public bool BypassCache => true;
}
