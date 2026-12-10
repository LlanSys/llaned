using LE.Application.Features.IAM.Users.Queries;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Users.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.QueryHandlers;

/// <summary>
/// Staff directory reads. Users are tenant-filtered by the IAM context; only active human accounts are returned,
/// projected to identifier, name and email.
/// </summary>
internal sealed class StaffDirectoryHandler(UserManager<AppUser> userManager)
    : IRequestHandler<SearchStaffDirectoryQuery, AppResponse<IReadOnlyList<DirectoryUserResponse>>>,
        IRequestHandler<ResolveStaffDirectoryQuery, AppResponse<IReadOnlyList<DirectoryUserResponse>>>
{
    public async Task<AppResponse<IReadOnlyList<DirectoryUserResponse>>> Handle(
        SearchStaffDirectoryQuery request,
        CancellationToken cancellationToken)
    {
        var take = Math.Clamp(request.Take, 1, StaffDirectory.MaxSearchResults);
        var query = ActiveUsers();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToUpperInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper and Contains to SQL.
            query = query.Where(user => user.Email!.ToUpper().Contains(search) || user.UserName!.ToUpper().Contains(search)
                || (user.FirstName + " " + user.LastName).ToUpper().Contains(search));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var users = await Project(query.OrderBy(user => user.FirstName).ThenBy(user => user.LastName).ThenBy(user => user.Id).Take(take))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<DirectoryUserResponse>>(users);
    }

    public async Task<AppResponse<IReadOnlyList<DirectoryUserResponse>>> Handle(
        ResolveStaffDirectoryQuery request,
        CancellationToken cancellationToken)
    {
        var ids = request.Ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal)
            .Take(ResolveDirectoryUsersRequest.MaxIds).ToList();

        if (ids.Count == 0)
        {
            return AppResponses.Success<IReadOnlyList<DirectoryUserResponse>>([]);
        }

        var users = await Project(ActiveUsers().Where(user => ids.Contains(user.Id))).ToListAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<DirectoryUserResponse>>(users);
    }

    private IQueryable<AppUser> ActiveUsers()
    {
        return userManager.Users.AsNoTracking().Where(user => user.Kind == AccountKind.Human && user.IsActive);
    }

    private static IQueryable<DirectoryUserResponse> Project(IQueryable<AppUser> query)
    {
        return query.Select(user => new DirectoryUserResponse(
            user.Id,
            (user.FirstName + " " + user.LastName).Trim() == string.Empty ? user.UserName! : (user.FirstName + " " + user.LastName).Trim(),
            user.Email,
            !user.EmailConfirmed));
    }
}
