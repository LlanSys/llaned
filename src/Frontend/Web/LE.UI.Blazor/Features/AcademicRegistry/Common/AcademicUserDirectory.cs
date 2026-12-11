using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.AcademicRegistry.Common;

/// <summary>Adapts the IAM staff directory API (staff-directory.search) for academic registry pickers.</summary>
internal sealed class AcademicUserDirectory(IBackendApiClient api, IOptions<BackendApiSettings> settings, IAuthSession session)
    : IAcademicUserDirectory
{
    private readonly BackendApiSettings _settings = settings.Value;

    public bool CanSearch => session.HasPermission(StaffDirectory.SearchPermission);

    public async Task<IReadOnlyList<AcademicUser>> SearchAsync(string? term, CancellationToken cancellationToken)
    {
        if (!CanSearch)
        {
            return [];
        }

        var endpoint = EndpointFormatter.Format(_settings.Endpoints.Iam.Users.DirectorySearch, _settings.Version)
            + "?take=" + StaffDirectory.MaxSearchResults
            + (string.IsNullOrWhiteSpace(term) ? string.Empty : "&search=" + Uri.EscapeDataString(term.Trim()));

        var response = await api.SendAsync<IReadOnlyList<DirectoryUserResponse>>(HttpMethod.Get, endpoint, cancellationToken: cancellationToken);
        return response.Data?.Select(ToUser).ToList() ?? [];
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

        var endpoint = EndpointFormatter.Format(_settings.Endpoints.Iam.Users.DirectoryResolve, _settings.Version);

        foreach (var batch in ids.Distinct(StringComparer.Ordinal).Chunk(ResolveDirectoryUsersRequest.MaxIds))
        {
            var response = await api.SendAsync<IReadOnlyList<DirectoryUserResponse>>(HttpMethod.Post, endpoint,
                new ResolveDirectoryUsersRequest(batch), cancellationToken: cancellationToken);

            foreach (var user in response.Data ?? [])
            {
                found[user.Id] = ToUser(user);
            }
        }

        return found;
    }

    private static AcademicUser ToUser(DirectoryUserResponse user)
    {
        return new AcademicUser(user.Id, user.DisplayName, user.Email, user.Invited);
    }
}
