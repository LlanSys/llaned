using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Shared.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.Features.Payments;

/// <summary>Payments:Enabled=false, the shipped default: nothing of the module is reachable, and roles keep working.</summary>
[Collection("Starter API")]
public sealed class PaymentsSwitchedOffTests(LlanEdWebApplicationFactory factory)
{
    private const string AdministratorRole = "Tenant Administrator";
    private const string PaymentsRole = "Payments Clerk";
    private const string Payments = "/api/v1/shared/payments";

    [Fact]
    public async Task PublicProviderCallbacksDoNotExist()
    {
        await using var off = SwitchedOff();
        using var on = factory.CreateClient();
        using var client = off.CreateClient();
        var reference = $"OFF{Guid.CreateVersion7():N}";
        var payload = new
        {
            TransID = reference,
            TransAmount = "10.00",
            BillRefNumber = reference,
            MSISDN = "254700000000",
            BusinessShortCode = "600000"
        };

        foreach (var path in new[] { "stripe/webhook", "mobile-money/stk-callback", "mobile-money/c2b-validation", "mobile-money/c2b-confirmation" })
        {
            using var reachable = await on.PostAsJsonAsync($"{Payments}/{path}", new
            {
            });

            Assert.NotEqual(HttpStatusCode.NotFound, reachable.StatusCode);
            using var gone = await client.PostAsJsonAsync($"{Payments}/{path}", payload);
            Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var records = scope.ServiceProvider.GetRequiredService<SharedDBContext>().PaymentRecords.IgnoreQueryFilters();
        Assert.False(await records.AnyAsync(item => item.ProviderReference == reference || item.CustomerReference == reference));
    }

    [Fact]
    public async Task AWorkspaceThatHasTheModuleLosesItsApiAndMenu()
    {
        await using var off = SwitchedOff();
        var workspace = await WorkspaceAsync("payments");
        var (id, token) = await AccountAsync(workspace, AdministratorRole);
        Assert.NotEmpty(id);
        using var on = Client(factory, token);
        using var client = Client(off, token);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(on, $"{Payments}/capabilities"));
        Assert.Contains("/payments", await on.GetStringAsync("/api/v1/iam/admin/menus/navigation/Sidebar"), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, $"{Payments}/capabilities"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, $"{Payments}/history"));
        Assert.DoesNotContain("/payments", await client.GetStringAsync("/api/v1/iam/admin/menus/navigation/Sidebar"), StringComparison.Ordinal);

        var profile = await client.GetFromJsonAsync<AppResponse<CurrentUserResponse>>("/api/v1/iam/auth/me");
        Assert.True(profile!.IsSuccess);
        Assert.DoesNotContain(profile.Data!.Permissions, key => key.StartsWith("payments.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModuleCannotBeAssignedAndIsNotShownAsAvailable()
    {
        await using var off = SwitchedOff();
        var workspace = await WorkspaceAsync();
        var (_, token) = await AccountAsync(Tenant.PlatformTenantId, role: null, staff: true);
        using var vendor = Client(off, token);

        var modules = await vendor.GetFromJsonAsync<AppResponse<IReadOnlyList<ModuleResponse>>>("/api/v1/control-plane/modules");
        Assert.False(modules!.Data!.Single(module => module.Key == "payments").IsImplemented);
        Assert.True(modules.Data!.Single(module => module.Key == "grading").IsImplemented);

        var path = $"/api/v1/control-plane/tenants/{workspace}/modules";
        using var refused = await vendor.PostAsJsonAsync(path, new AddTenantModuleRequest { ModuleKey = "payments" });
        Assert.False((await refused.Content.ReadFromJsonAsync<AppResponse<TenantResponse>>())!.IsSuccess);
        using var allowed = await vendor.PostAsJsonAsync(path, new AddTenantModuleRequest { ModuleKey = "academic-registry" });
        Assert.True((await allowed.Content.ReadFromJsonAsync<AppResponse<TenantResponse>>())!.IsSuccess);
    }

    [Fact]
    public async Task LeftoverPaymentPermissionsDoNotBlockAppointingAnAdministrator()
    {
        await using var off = SwitchedOff();
        var workspace = await WorkspaceAsync("payments");
        var (_, token) = await AccountAsync(workspace, AdministratorRole);
        var (colleague, _) = await AccountAsync(workspace, role: null);

        await using (var scope = Scope(workspace))
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
            var role = await roles.FindByNameAsync(AdministratorRole);
            Assert.Contains(await roles.GetClaimsAsync(role!), claim => claim.Value == "payments.admin");
        }

        using var administrator = Client(off, token);
        Assert.True(await SetRolesAsync(administrator, colleague, AdministratorRole));
        Assert.True(await SetRolesAsync(administrator, colleague));
    }

    [Fact]
    public async Task NobodyHandsOutSwitchedOffPermissionsTheyDoNotHoldThemselves()
    {
        await using var off = SwitchedOff();
        var workspace = await WorkspaceAsync("payments");
        await CreateRoleAsync(workspace, "User Manager", "users.view", "users.manage_roles");
        await CreateRoleAsync(workspace, PaymentsRole, "users.view", "payments.admin");
        await CreateRoleAsync(workspace, "User Reader", "users.view");
        var (_, token) = await AccountAsync(workspace, "User Manager");
        var (colleague, _) = await AccountAsync(workspace, role: null);
        using var manager = Client(off, token);

        // The permission would come back to life when the module is switched on again.
        Assert.False(await SetRolesAsync(manager, colleague, PaymentsRole));
        Assert.True(await SetRolesAsync(manager, colleague, "User Reader"));
    }

    private WebApplicationFactory<Program> SwitchedOff()
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Payments:Enabled"] = "false" })));
    }

    private static HttpClient Client(WebApplicationFactory<Program> host, string token)
    {
        var client = host.CreateClient(new()
        {
            HandleCookies = false
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    private static async Task<bool> SetRolesAsync(HttpClient client, string userId, params string[] roles)
    {
        using var response = await client.PutAsJsonAsync($"/api/v1/iam/admin/users/{userId}/roles", new UpdateUserRolesRequest(roles));
        return response.IsSuccessStatusCode && (await response.Content.ReadFromJsonAsync<AppResponse<UserRolesResponse>>())!.IsSuccess;
    }

    /// <summary>Set up while payments is on, so the administrator role receives the module's permissions.</summary>
    private async Task<Guid> WorkspaceAsync(params string[] modules)
    {
        var id = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(id, modules);
        var (_, token) = await AccountAsync(Tenant.PlatformTenantId, role: null, staff: true);
        using var vendor = Client(factory, token);
        using var response = await vendor.PostAsJsonAsync($"/api/v1/control-plane/tenants/{id}/workspace",
            new InitializeWorkspaceRequest($"admin-{id:N}@example.test", "Tenant", "Owner", false));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return id;
    }

    private async Task CreateRoleAsync(Guid tenantId, string name, params string[] permissions)
    {
        await using var scope = Scope(tenantId);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var role = new AppRole { Id = Guid.CreateVersion7().ToString(), TenantId = tenantId, Name = name };
        Assert.True((await roles.CreateAsync(role)).Succeeded);

        foreach (var permission in permissions)
        {
            Assert.True((await roles.AddClaimAsync(role, new Claim("permission", permission))).Succeeded);
        }
    }

    private async Task<(string UserId, string Token)> AccountAsync(Guid tenantId, string? role, bool staff = false)
    {
        await using var scope = Scope(tenantId);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var name = $"payments-off-{Guid.CreateVersion7():N}";
        var user = AppUser.CreateAccount(DateTimeOffset.UnixEpoch, tenantId, name, "Payments", "Off", $"{name}@example.test", null, "test");
        user.IsActive = true;
        user.EmailConfirmed = true;
        user.TwoFactorEnabled = true;
        Assert.True((await users.CreateAsync(user)).Succeeded);

        if (role is not null)
        {
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        }

        if (staff)
        {
            Assert.True((await users.AddClaimsAsync(user, PlatformPermissions.All.Select(key => new Claim("permission", key))
                .Append(new Claim("platform_staff", "true")))).Succeeded);
        }

        var session = await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .CreateSessionAsync(user.Id, Guid.CreateVersion7(), "127.0.0.1", "test");

        Assert.True(session.IsSuccess);
        var claims = await scope.ServiceProvider.GetRequiredService<IClaimsService>().GetUserClaimsAsync(user, session.Data);
        claims.Add(new Claim("amr", "mfa"));
        return (user.Id, await scope.ServiceProvider.GetRequiredService<IJwtService>().CreateTokenAsync(claims));
    }

    private AsyncServiceScope Scope(Guid tenantId)
    {
        var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
        return scope;
    }
}
