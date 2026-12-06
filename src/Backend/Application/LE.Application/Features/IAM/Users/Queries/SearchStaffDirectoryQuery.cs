using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Queries;

/// <summary>Searches active human accounts in the current workspace. The tenant comes from the request context.</summary>
public sealed record SearchStaffDirectoryQuery(string? Search, int Take) : IRequest<AppResponse<IReadOnlyList<DirectoryUserResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The staff directory is access-controlled and must reflect account and role changes immediately.";
}
