using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LE.Application.Features.IAM.ExternalSignIn.Commands;
using LE.Application.Features.IAM.ExternalSignIn.Queries;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.IAM.ExternalSignIn.Enums;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ExternalSignIn;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.ApiTests;

/// <summary>
/// Sign-in through the real callback with a stand-in for the validated provider token: only connected directories get
/// in, accounts are never created, and students cannot use a provider at all.
/// </summary>
[Collection("Starter API")]
public sealed class SignInEnforcementTests(LlanEdWebApplicationFactory factory)
{
    private const string Callback = "/api/v1/iam/auth/sso/callback";
    private const string ClientOrigin = "https://app.example.test";
    private const string GoogleIssuer = "https://accounts.google.com";

    [Fact]
    public async Task MicrosoftSignsInOnlyFromADirectoryConnectedToTheWorkspace()
    {
        await using var host = Host();
        var workspace = await RegisterAsync();
        var directory = Guid.CreateVersion7().ToString("D");
        var person = Guid.CreateVersion7().ToString("D");
        await AddUserAsync(host, workspace, ExternalSignInProviders.Microsoft, MicrosoftKey(directory, person));

        Assert.Equal("identity", await MicrosoftAsync(host, workspace, directory, person));

        await BindAsync(host, workspace, directory);
        Assert.Null(await MicrosoftAsync(host, workspace, directory, person));

        // The same person id in another directory is somebody else, and that directory is not connected.
        Assert.Equal("identity", await MicrosoftAsync(host, workspace, Guid.CreateVersion7().ToString("D"), person));

        // Another workspace does not share the connection.
        var other = await RegisterAsync();
        await AddUserAsync(host, other, ExternalSignInProviders.Microsoft, MicrosoftKey(directory, person) + "-other");
        Assert.Equal("identity", await MicrosoftAsync(host, other, directory, person));

        var binding = Assert.Single((await SendAsync(host, workspace, new GetSignInBindingsQuery())).Data!.Bindings);
        Assert.True((await SendAsync(host, workspace, new RemoveSignInBindingCommand(binding.Id))).IsSuccess);
        Assert.Equal("identity", await MicrosoftAsync(host, workspace, directory, person));
    }

    [Fact]
    public async Task GoogleNeedsAConnectedDomainAndPersonalAccountsAreRefused()
    {
        await using var host = Host();
        var workspace = await RegisterAsync();
        var domain = $"uni-{workspace:N}.example";
        var subject = $"google-{workspace:N}";
        await AddUserAsync(host, workspace, ExternalSignInProviders.Google, Hash($"{GoogleIssuer}\n{subject}"));
        await BindAsync(host, workspace, domain, ExternalSignInProviders.Google);

        Assert.Null(await GoogleAsync(host, workspace, subject, domain));
        Assert.Equal("identity", await GoogleAsync(host, workspace, subject, "elsewhere.example"));
        Assert.Equal("identity", await GoogleAsync(host, workspace, subject, null));
    }

    [Fact]
    public async Task AConnectedDirectoryNeverCreatesAccounts()
    {
        await using var host = Host();
        var workspace = await RegisterAsync();
        var directory = Guid.CreateVersion7().ToString("D");
        await BindAsync(host, workspace, directory);

        Assert.Equal("identity", await MicrosoftAsync(host, workspace, directory, Guid.CreateVersion7().ToString("D")));

        await using var scope = Scope(host, workspace);
        var iam = scope.ServiceProvider.GetRequiredService<IamDBContext>();
        Assert.False(await iam.Users.AnyAsync(user => user.TenantId == workspace));
        var stored = await iam.WorkspaceSignInBindings.SingleAsync(item => item.TenantId == workspace);
        Assert.Equal(SignInAccountCreation.InviteOnly, stored.AccountCreation);
        Assert.Null(stored.AutoJoinRoleId);
    }

    [Fact]
    public async Task StudentsCannotSignInWithOrConnectAProvider()
    {
        await using var host = Host();
        var workspace = await RegisterAsync();
        var directory = Guid.CreateVersion7().ToString("D");
        var person = Guid.CreateVersion7().ToString("D");
        await BindAsync(host, workspace, directory);

        var student = AppUser.CreateStudentAccount(DateTimeOffset.UnixEpoch, workspace, Guid.CreateVersion7(), "Jane Wanjiru",
            $"student-{workspace:N}@example.test", "fixture");

        await using (var scope = Scope(host, workspace))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            Assert.True((await users.CreateAsync(student)).Succeeded);

            // Even a ticket issued for the student cannot be used to connect.
            var ticket = await scope.ServiceProvider.GetRequiredService<SsoCodeStore>()
                .IssueAsync(student, ExternalSignInProviders.Microsoft, CancellationToken.None);

            var connected = await scope.ServiceProvider.GetRequiredService<IExternalIdentityConnection>()
                .ConnectAsync(ticket, ExternalSignInProviders.Microsoft, MicrosoftKey(directory, person), CancellationToken.None);

            Assert.False(connected.IsSuccess);
            Assert.Empty(await users.GetLoginsAsync(student));

            // And a link that somehow exists does not sign the student in.
            var login = new UserLoginInfo(ExternalSignInProviders.Microsoft, MicrosoftKey(directory, person), "Microsoft");
            Assert.True((await users.AddLoginAsync(student, login)).Succeeded);
        }

        Assert.Equal("identity", await MicrosoftAsync(host, workspace, directory, person));
    }

    [Fact]
    public async Task ConnectingExplainsAWrongPasswordAndALockedAccount()
    {
        const string password = "Correct-Horse-42!";
        await using var host = Host();
        var workspace = await RegisterAsync();
        await AddUserAsync(host, workspace, ExternalSignInProviders.Google, $"unused-{workspace:N}");
        await using var scope = Scope(host, workspace);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByNameAsync($"lecturer-{workspace:N}"))!;
        Assert.True((await users.AddPasswordAsync(user, password)).Succeeded);

        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim("session_id", Guid.CreateVersion7().ToString()),
                new Claim("tenant_id", workspace.ToString())
            ], "Test"))
        };

        var connections = scope.ServiceProvider.GetRequiredService<IExternalIdentityConnection>();
        Task<AppResponse<string>> TryAsync(string value) => connections.StartAsync(
            new ConnectExternalIdentityRequest(ExternalSignInProviders.Microsoft, value), CancellationToken.None);

        Assert.True((await TryAsync(password)).IsSuccess);
        Assert.Contains("password is incorrect", (await TryAsync("wrong")).Message, StringComparison.Ordinal);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await TryAsync("wrong");
        }

        // Once locked, the right password is refused too, so the message must say why.
        var locked = await TryAsync(password);
        Assert.False(locked.IsSuccess);
        Assert.Contains("Too many incorrect password attempts", locked.Message, StringComparison.Ordinal);
    }

    private WebApplicationFactory<Program> Host()
    {
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalSignIn:PublicApiOrigin"] = "https://api.example.test",
                ["ExternalSignIn:ClientOrigins:0"] = ClientOrigin,
                ["RateLimiting:Enabled"] = "false"
            }));

            builder.ConfigureTestServices(services => services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.SchemeMap[IdentityConstants.ExternalScheme].HandlerType = typeof(TestExternalSignInHandler);

                foreach (var provider in new[] { ExternalSignInProviders.Microsoft, ExternalSignInProviders.Google })
                {
                    if (!options.SchemeMap.ContainsKey(provider))
                    {
                        options.AddScheme<TestExternalSignInHandler>(provider, provider);
                    }
                }
            }));
        });
    }

    private async Task<Guid> RegisterAsync()
    {
        var workspace = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(workspace);
        return workspace;
    }

    private static async Task AddUserAsync(WebApplicationFactory<Program> host, Guid workspace, string provider, string key)
    {
        await using var scope = Scope(host, workspace);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var name = $"lecturer-{workspace:N}";
        var user = AppUser.CreateAccount(DateTimeOffset.UnixEpoch, workspace, name, "Test", "Lecturer", name + "@example.test", null, "fixture");
        user.IsActive = true;
        user.EmailConfirmed = true;
        Assert.True((await users.CreateAsync(user)).Succeeded);
        Assert.True((await users.AddLoginAsync(user, new UserLoginInfo(provider, key, provider))).Succeeded);
    }

    private static async Task BindAsync(WebApplicationFactory<Program> host, Guid workspace, string directory,
        string provider = ExternalSignInProviders.Microsoft)
    {
        var link = await SendAsync(host, workspace, new RequestSignInBindingCommand(provider));
        var ticket = QueryHelpers.ParseQuery(new Uri(link.Data!.Link).Query)["ticket"].ToString();
        var expected = provider == ExternalSignInProviders.Microsoft ? directory : null;
        Assert.True((await SendAsync(host, workspace, new CompleteSignInBindingCommand(ticket, provider, directory, directory, expected))).IsSuccess);
    }

    private static Task<string?> MicrosoftAsync(WebApplicationFactory<Program> host, Guid workspace, string directory, string person)
    {
        return CallbackAsync(host, workspace, ExternalSignInProviders.Microsoft, ("tid", directory), ("oid", person));
    }

    private static Task<string?> GoogleAsync(WebApplicationFactory<Program> host, Guid workspace, string subject, string? domain)
    {
        (string, string)[] claims = [("st_validated_issuer", GoogleIssuer), ("sub", subject), ("email_verified", "true")];
        return CallbackAsync(host, workspace, ExternalSignInProviders.Google, domain is null ? claims : [.. claims, ("hd", domain)]);
    }

    /// <summary>Null when the person was signed in, otherwise the error the app is told.</summary>
    private static async Task<string?> CallbackAsync(WebApplicationFactory<Program> host, Guid workspace, string provider,
        params (string Type, string Value)[] claims)
    {
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, Callback);
        request.Headers.Add(TestExternalSignInHandler.StateHeader + "st_tenant", workspace.ToString());
        request.Headers.Add(TestExternalSignInHandler.StateHeader + "st_return", ClientOrigin + "/iam/sso-callback");
        request.Headers.Add(TestExternalSignInHandler.StateHeader + "st_provider", provider);

        foreach (var (type, value) in claims)
        {
            request.Headers.Add(TestExternalSignInHandler.ClaimHeader + type, value);
        }

        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.Redirect, await response.Content.ReadAsStringAsync());
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.True(query.ContainsKey("code") ^ query.ContainsKey("error"));
        return query.TryGetValue("error", out var error) ? error.ToString() : null;
    }

    private static string MicrosoftKey(string directory, string person)
    {
        return Hash($"entra\n{directory}\n{person}");
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    private static async Task<TResponse> SendAsync<TResponse>(WebApplicationFactory<Program> host, Guid workspace, IRequest<TResponse> request)
    {
        await using var scope = Scope(host, workspace);
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private static AsyncServiceScope Scope(WebApplicationFactory<Program> host, Guid workspace)
    {
        var scope = host.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = workspace;
        return scope;
    }
}
