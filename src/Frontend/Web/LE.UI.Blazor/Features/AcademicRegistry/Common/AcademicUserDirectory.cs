using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Common;

/// <summary>Adapts the IAM administration user search for academic registry pickers.</summary>
internal sealed class AcademicUserDirectory(IIamAdminService iam, IAuthSession session) : IAcademicUserDirectory
{
    private const int MaxResolvePages = 10;

    public bool CanSearch => session.HasPermission("users.view");

    public async Task<IReadOnlyList<AcademicUser>> SearchAsync(string? term, CancellationToken cancellationToken)
    {
        if (!CanSearch)
        {
            return [];
        }

        var response = await iam.SearchUsersAsync(new AdminUserSearchRequest(GlobalSearch: term, Status: "Active", PageSize: 20));
        return response.Data?.Items.Select(ToUser).ToList() ?? [];
    }

    public async Task<IReadOnlyDictionary<string, AcademicUser>> ResolveAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var found = new Dictionary<string, AcademicUser>(StringComparer.Ordinal);

        if (!CanSearch || ids.Count == 0)
        {
            return found;
        }

        var wanted = ids.ToHashSet(StringComparer.Ordinal);
        string? cursor = null;

        for (var page = 0; page < MaxResolvePages && found.Count < wanted.Count; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await iam.SearchUsersAsync(new AdminUserSearchRequest(Cursor: cursor, PageSize: 50));

            if (response.Data is null)
            {
                break;
            }

            foreach (var user in response.Data.Items.Where(item => wanted.Contains(item.Id)))
            {
                found[user.Id] = ToUser(user);
            }

            if (!response.Data.HasNextPage)
            {
                break;
            }

            cursor = response.Data.NextCursor;
        }

        return found;
    }

    private static AcademicUser ToUser(AdminUserListResponse user)
    {
        var name = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName;
        return new AcademicUser(user.Id, name, string.IsNullOrWhiteSpace(user.Email) ? null : user.Email);
    }
}
