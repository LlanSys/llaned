using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.Features.IAM;

[Collection("Starter API")]
public sealed class StaffDirectoryApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/iam/directory/users";

    [Fact]
    public async Task SearchReturnsOnlyActiveUsersOfTheCallersWorkspaceWithMinimalFields()
    {
        var tenant = Guid.CreateVersion7();
        var other = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        await factory.RegisterTenantAsync(other);
        var marker = "dir" + Guid.CreateVersion7().ToString("N")[..8];
        var active = await AddUserAsync(tenant, marker, "Achieng", active: true);
        await AddUserAsync(tenant, marker, "Inactive", active: false);
        var foreign = await AddUserAsync(other, marker, "Foreign", active: true);
        using var client = Client(tenant, StaffDirectory.SearchPermission);

        var response = await client.GetAsync($"{Root}?search={marker}&take=500");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = Assert.Single(json.RootElement.GetProperty("data").EnumerateArray());
        Assert.Equal(["displayName", "email", "id", "invited"], item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(active, item.GetProperty("id").GetString());
        Assert.Equal("Achieng Lecturer", item.GetProperty("displayName").GetString());

        // Capitals do not matter, and a full name is found.
        foreach (var search in new[] { marker.ToUpperInvariant(), $"{marker}-ACHIENG", $"{marker.ToUpperInvariant()}.achieng@EXAMPLE.test" })
        {
            Assert.Equal(active, Assert.Single(await SearchAsync(client, search)).Id);
        }

        Assert.Contains(await SearchAsync(client, "achieng LECT"), user => user.Id == active);

        var resolved = await client.PostAsJsonAsync(Root + "/resolve", new ResolveDirectoryUsersRequest([active, foreign, "missing"]));
        resolved.EnsureSuccessStatusCode();
        var users = (await resolved.Content.ReadFromJsonAsync<AppResponse<IReadOnlyList<DirectoryUserResponse>>>())!.Data!;
        Assert.Equal(active, Assert.Single(users).Id);

        var tooMany = Enumerable.Range(0, ResolveDirectoryUsersRequest.MaxIds + 1).Select(index => $"id-{index}").ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Root + "/resolve", new ResolveDirectoryUsersRequest(tooMany))).StatusCode);
    }

    [Fact]
    public async Task DirectoryRequiresTheSearchPermission()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        using var client = Client(tenant, "users.create");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync(Root + "/resolve", new ResolveDirectoryUsersRequest(["x"]))).StatusCode);
    }

    private static async Task<IReadOnlyList<DirectoryUserResponse>> SearchAsync(HttpClient client, string search)
    {
        var response = await client.GetFromJsonAsync<AppResponse<IReadOnlyList<DirectoryUserResponse>>>($"{Root}?search={Uri.EscapeDataString(search)}");
        return response!.Data!;
    }

    private async Task<string> AddUserAsync(Guid tenant, string marker, string firstName, bool active)
    {
        string connection;

        using (var scope = factory.Services.CreateScope())
        {
            connection = scope.ServiceProvider.GetRequiredService<IamDBContext>().Database.GetConnectionString()!;
        }

        await using var iam = new IamPostgreSqlDBContext(new DbContextOptionsBuilder<IamPostgreSqlDBContext>()
            .UseNpgsql(connection).Options, TimeProvider.System);

        var user = AppUser.CreateAccount(DateTimeOffset.UnixEpoch, tenant, $"{marker}-{firstName}", firstName, "Lecturer",
            $"{marker}.{firstName}@example.test", null, "fixture");

        user.IsActive = active;
        iam.Users.Add(user);
        await iam.SaveChangesAsync();
        return user.Id;
    }

    private HttpClient Client(Guid tenant, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", "directory-test-actor");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
    }
}
