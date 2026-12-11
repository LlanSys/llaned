using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using LE.Application.Features.IAM.Users.Commands;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.Features.AcademicRegistry;

[Collection("Starter API")]
public sealed class LecturerInvitationApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/academic-registry";
    private static readonly string Registrar = string.Join(',', AcademicRegistryAccess.Permissions);

    [Fact]
    public async Task RegistrarInvitesALecturerWhoIsAddedToTheCourseAndCanAcceptTheInvitation()
    {
        var tenant = await RegisterAsync();
        var role = await ApplyLecturerTemplateAsync(tenant);
        Assert.True(role.GivenToInvitedLecturers);
        using var registrar = Client(tenant, Registrar);
        using var mail = Mail();
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registrar);
        var email = $"lecturer-{Guid.CreateVersion7():N}@example.test";

        var invited = await PostAsync<OfferingDetailResponse>(registrar, $"/offerings/{offering.Offering.Id}/lecturers/invite",
            new InviteLecturerRequest { FirstName = "Grace", LastName = "Otieno", Email = email, Role = "Lead" });

        var lecturer = Assert.Single(invited.Lecturers);
        Assert.Equal("Lead", lecturer.Role);

        // A course can be activated while its lead is still invited.
        var active = await PostAsync<OfferingDetailResponse>(registrar, $"/offerings/{offering.Offering.Id}/activate", null);
        Assert.Equal("Active", active.Offering.Status);

        var body = await ReadEmailAsync(mail, email, 1);
        var link = new Uri(WebUtility.HtmlDecode(Regex.Match(body, "href=\"([^\"]+)\"").Groups[1].Value));
        var query = QueryHelpers.ParseQuery(link.Query);
        Assert.Equal(lecturer.UserId, query["userId"].ToString());

        // Inviting the same email again offers the existing account instead.
        using var again = await registrar.PostAsJsonAsync($"{Root}/offerings/{offering.Offering.Id}/lecturers/invite",
            new InviteLecturerRequest { FirstName = "Grace", LastName = "Otieno", Email = email.ToUpperInvariant(), Role = "Assistant" });

        await AssertRefusedAsync(again, LecturerInvitationErrors.ExistingAccount);

        // Resend sends another email while the invitation is unaccepted.
        await PostAsync<OfferingDetailResponse>(registrar, $"/offerings/{offering.Offering.Id}/lecturers/{lecturer.UserId}/invitation", null);
        await ReadEmailAsync(mail, email, 2);

        // The lecturer gets only the approved role.
        using var admin = Admin(tenant);
        var roles = await admin.GetFromJsonAsync<AppResponse<UserRolesResponse>>($"/api/v1/iam/admin/users/{lecturer.UserId}/roles");
        Assert.Equal([role.Name], roles!.Data!.Roles);

        using var anonymous = factory.CreateClient(new()
        {
            HandleCookies = false
        });

        anonymous.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
        const string password = "LecturerPassword42!";
        using var accepted = await anonymous.PostAsJsonAsync("/api/v1/iam/auth/invitation/accept",
            new AcceptAccountInvitationRequest(lecturer.UserId, query["token"].ToString(), password, password));

        Assert.True((await accepted.Content.ReadFromJsonAsync<AppResponse<bool>>())!.IsSuccess);

        using var resend = await registrar.PostAsync($"{Root}/offerings/{offering.Offering.Id}/lecturers/{lecturer.UserId}/invitation", null);
        Assert.False(resend.IsSuccessStatusCode);
    }

    [Fact]
    public async Task AnInvitedLecturerCanAcceptOnlyWithAProviderAccountForTheInvitedEmail()
    {
        var tenant = await RegisterAsync();
        await ApplyLecturerTemplateAsync(tenant);
        using var registrar = Client(tenant, Registrar);
        using var mail = Mail();
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registrar);
        var email = $"provider-{Guid.CreateVersion7():N}@example.test";
        var invited = await PostAsync<OfferingDetailResponse>(registrar, $"/offerings/{offering.Offering.Id}/lecturers/invite",
            new InviteLecturerRequest { FirstName = "Peter", LastName = "Mwangi", Email = email, Role = "Assistant" });

        var userId = Assert.Single(invited.Lecturers).UserId;
        var body = await ReadEmailAsync(mail, email, 1);
        var link = new Uri(WebUtility.HtmlDecode(Regex.Match(body, "href=\"([^\"]+)\"").Groups[1].Value));
        var token = QueryHelpers.ParseQuery(link.Query)["token"].ToString();
        var subject = $"subject-{Guid.CreateVersion7():N}";
        var accept = new AcceptAccountInvitationWithProviderCommand(userId, token, "Google", subject, email.ToUpperInvariant());

        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        Assert.False((await sender.Send(accept with
        {
            VerifiedEmail = "someone-else@example.test"
        })).IsSuccess);

        Assert.False((await sender.Send(accept with
        {
            VerifiedEmail = null
        })).IsSuccess);

        Assert.False((await sender.Send(accept with
        {
            Token = "not-the-token"
        })).IsSuccess);

        var accepted = await sender.Send(accept);
        Assert.True(accepted.IsSuccess, accepted.Message);
        Assert.False(string.IsNullOrEmpty(accepted.Data));

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByLoginAsync("Google", subject);
        Assert.Equal(userId, user!.Id);
        Assert.True(user.EmailConfirmed);

        // The link is used up.
        Assert.False((await sender.Send(accept with
        {
            ProviderKey = subject + "-again"
        })).IsSuccess);
    }

    [Fact]
    public async Task StudentsAndUnapprovedRolesAreRefusedAndNoAccountIsCreated()
    {
        var tenant = await RegisterAsync();
        using var registrar = Client(tenant, Registrar);
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registrar);
        var invite = $"{Root}/offerings/{offering.Offering.Id}/lecturers/invite";

        // No role approved yet.
        using var noRoles = await registrar.PostAsJsonAsync(invite,
            new InviteLecturerRequest { FirstName = "Ann", LastName = "Kim", Email = "ann@example.test" });

        await AssertRefusedAsync(noRoles, LecturerInvitationErrors.NoRoles);

        var role = await ApplyLecturerTemplateAsync(tenant);

        // A student on a class list, even without an account yet.
        var studentEmail = $"student-{Guid.CreateVersion7():N}@example.test";
        await PostAsync<RosterEntryResponse>(registrar, $"/offerings/{offering.Offering.Id}/roster/students",
            new EnrollStudentRequest { RegistrationNumber = "INV/001", FullName = "Jane Wanjiru", Email = studentEmail });

        using var student = await registrar.PostAsJsonAsync(invite,
            new InviteLecturerRequest { FirstName = "Jane", LastName = "Wanjiru", Email = studentEmail.ToUpperInvariant() });

        await AssertRefusedAsync(student, LecturerInvitationErrors.Student);

        // An administrator withdraws the role.
        using var admin = Admin(tenant);
        using var withdrawn = await admin.PutAsJsonAsync($"/api/v1/iam/admin/roles/{role.Id}/invited-lecturers",
            new SetRoleForInvitedLecturersRequest(false));

        withdrawn.EnsureSuccessStatusCode();
        using var withdrawnInvite = await registrar.PostAsJsonAsync(invite,
            new InviteLecturerRequest { FirstName = "Ann", LastName = "Kim", Email = "ann@example.test" });

        await AssertRefusedAsync(withdrawnInvite, LecturerInvitationErrors.NoRoles);

        // A registrar cannot approve roles, and the administrator role can never be approved.
        using var forbidden = await registrar.PutAsJsonAsync($"/api/v1/iam/admin/roles/{role.Id}/invited-lecturers",
            new SetRoleForInvitedLecturersRequest(true));

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var roles = await admin.GetFromJsonAsync<AppResponse<IReadOnlyList<AdminRoleListResponse>>>("/api/v1/iam/admin/roles");
        Assert.False(Assert.Single(roles!.Data!, item => item.Id == role.Id).GivenToInvitedLecturers);

        var detail = await admin.GetFromJsonAsync<AppResponse<OfferingDetailResponse>>($"{Root}/offerings/{offering.Offering.Id}");
        Assert.Empty(detail!.Data!.Lecturers);
    }

    private async Task<AdminRoleListResponse> ApplyLecturerTemplateAsync(Guid tenant)
    {
        using var admin = Admin(tenant);
        var catalogue = await admin.GetFromJsonAsync<AppResponse<IReadOnlyList<CatalogueEntryResponse>>>("/api/v1/modules/available");
        var template = catalogue!.Data!.Single(entry => entry.Key == "assessment-lecturer");
        using var response = await admin.PostAsJsonAsync("/api/v1/iam/admin/roles/apply-template",
            new ApplyRoleTemplateRequest(template.Key, "Lecturer", template.Version));

        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, text);
        return (await response.Content.ReadFromJsonAsync<AppResponse<AdminRoleListResponse>>())!.Data!;
    }

    private static async Task AssertRefusedAsync(HttpResponseMessage response, string code)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains(code, text, StringComparison.Ordinal);
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string path, object? body)
    {
        return await AcademicRegistryApiTests.PostAsync<T>(client, path, body);
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey);
        return tenant;
    }

    private HttpClient Admin(Guid tenant)
    {
        return Client(tenant, string.Join(',', new[]
        {
            "menus.view", "roles.view", "roles.create", "roles.edit", "roles.manage_permissions", "users.view", "users.manage_roles", "staff-directory.search"
        }.Concat(AssessmentAccess.Permissions).Concat(AcademicRegistryAccess.Permissions)));
    }

    private HttpClient Client(Guid tenant, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", "registry-test-actor");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
    }

    private HttpClient Mail()
    {
        var mail = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient();
        mail.BaseAddress = factory.MailpitApi;
        return mail;
    }

    private static async Task<string> ReadEmailAsync(HttpClient client, string email, int expected)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var summary = await client.GetFromJsonAsync<JsonDocument>("/api/v1/messages");
            var messages = summary!.RootElement.GetProperty("messages").EnumerateArray().Where(message =>
                message.GetProperty("Subject").GetString() == "Your account invitation" && message.GetProperty("To").EnumerateArray()
                    .Any(recipient => recipient.GetProperty("Address").GetString() == email)).ToList();

            if (messages.Count >= expected || attempt == 20)
            {
                Assert.Equal(expected, messages.Count);
                using var content = await client.GetFromJsonAsync<JsonDocument>("/api/v1/message/" + messages[0].GetProperty("ID").GetString());
                return content!.RootElement.GetProperty("HTML").GetString()!;
            }

            await Task.Delay(250);
        }
    }
}
