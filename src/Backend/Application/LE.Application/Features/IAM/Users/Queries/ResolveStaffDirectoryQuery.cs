using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Queries;

/// <summary>Resolves identifiers to directory entries; identifiers outside the current workspace are ignored.</summary>
public sealed record ResolveStaffDirectoryQuery(IReadOnlyList<string> Ids) : IRequest<AppResponse<IReadOnlyList<DirectoryUserResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The staff directory is access-controlled and must reflect account and role changes immediately.";
}
