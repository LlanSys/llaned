using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.Features.AcademicRegistry;

[Collection("Starter API")]
public sealed class AcademicRegistryApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/academic-registry";
    private static readonly string AllPermissions = string.Join(',', AcademicRegistryAccess.Permissions);

    [Fact]
    public async Task StructureResourcesSupportCrudPagingAndNormalisedUniqueCodes()
    {
        var tenant = await RegisterAsync();
        using var client = Client(tenant, AllPermissions);

        var faculty = await CreateAsync<FacultyResponse>(client, "/faculties", new FacultyRequest { Code = " sci ", Name = "Science" });
        Assert.Equal("SCI", faculty.Code);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync(Root + "/faculties", new FacultyRequest { Code = "SCI", Name = "Dup" })).StatusCode);

        var department = await CreateAsync<DepartmentResponse>(client, "/departments",
            new DepartmentRequest { FacultyId = faculty.Id, Code = "CSC", Name = "Computer Science" });

        var programme = await CreateAsync<ProgrammeResponse>(client, "/programmes",
            new ProgrammeRequest { DepartmentId = department.Id, Code = "BSC-CS", Name = "BSc Computer Science", Level = "Degree", DurationTerms = 8 });

        Assert.Equal("Degree", programme.Level);

        for (var index = 1; index <= 3; index++)
        {
            await CreateAsync<CourseResponse>(client, "/courses",
                new CourseRequest { DepartmentId = department.Id, Code = $"csc  30{index}", Title = $"Course {index}", CreditHours = 3 });
        }

        var page = await GetAsync<AcademicPage<CourseResponse>>(client, "/courses?page=2&pageSize=2&parentId=" + department.Id);
        Assert.Equal(3, page.TotalRecords);
        Assert.Equal("CSC 303", Assert.Single(page.Items).Code);
        var search = await GetAsync<AcademicPage<CourseResponse>>(client, "/courses?search=course%202");
        Assert.Equal("CSC 302", Assert.Single(search.Items).Code);

        var update = await client.PutAsJsonAsync(Root + "/faculties/" + faculty.Id, new FacultyRequest { Code = "SCI", Name = "Sciences" });
        update.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.DeleteAsync(Root + "/faculties/" + faculty.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(Root + "/programmes", new ProgrammeRequest { DepartmentId = department.Id, Code = "X", Name = "X", Level = "Unknown" })).StatusCode);

        var lone = await CreateAsync<FacultyResponse>(client, "/faculties", new FacultyRequest { Code = "ART", Name = "Arts" });
        (await client.DeleteAsync(Root + "/faculties/" + lone.Id)).EnsureSuccessStatusCode();
        var faculties = await GetAsync<AcademicPage<FacultyResponse>>(client, "/faculties");
        Assert.Equal("Sciences", Assert.Single(faculties.Items).Name);
        await CreateAsync<FacultyResponse>(client, "/faculties", new FacultyRequest { Code = "art", Name = "Arts again" });
    }

    [Fact]
    public async Task TermsCannotOverlapWhileActiveAndClosedTermsAreReadOnly()
    {
        var tenant = await RegisterAsync();
        using var client = Client(tenant, AllPermissions);
        var first = await CreateTermAsync(client, "2026/27 Semester 1", new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 20));
        var overlapping = await CreateTermAsync(client, "Overlap", new DateOnly(2026, 12, 1), new DateOnly(2027, 3, 1));

        (await client.PostAsync($"{Root}/terms/{first.Id}/activate", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsync($"{Root}/terms/{overlapping.Id}/activate", null)).StatusCode);
        (await client.PostAsync($"{Root}/terms/{first.Id}/close", null)).EnsureSuccessStatusCode();
        (await client.PostAsync($"{Root}/terms/{overlapping.Id}/activate", null)).EnsureSuccessStatusCode();

        var edit = await client.PutAsJsonAsync($"{Root}/terms/{first.Id}", new TermRequest
        {
            Name = "Renamed",
            Kind = "Semester",
            StartsOn = new DateOnly(2026, 9, 1),
            EndsOn = new DateOnly(2026, 12, 20)
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, edit.StatusCode);
        var active = await GetAsync<AcademicPage<TermResponse>>(client, "/terms?status=Active");
        Assert.Equal("Overlap", Assert.Single(active.Items).Name);
    }

    [Fact]
    public async Task OnlyActiveStaffOfTheWorkspaceCanBeLecturersOrHeadsOfDepartment()
    {
        var tenant = await RegisterAsync();
        var other = await RegisterAsync();
        await factory.CreateStaffAsync(tenant, "active", "inactive");
        await factory.DeactivateStaffAsync(tenant, "inactive");
        await factory.CreateStaffAsync(other, "active");
        using var client = Client(tenant, AllPermissions);
        var offering = await CreateOfferingAsync(client);
        var id = offering.Offering.Id;
        var department = (await GetAsync<AcademicPage<DepartmentResponse>>(client, "/departments")).Items.Single();

        foreach (var refused in new[]
        {
            "nobody", TestStaff.Id(tenant, "inactive"), TestStaff.Id(other, "active"), await factory.CreateStudentAsync(tenant)
        })
        {
            await AssertRefusedAsync(await client.PostAsJsonAsync($"{Root}/offerings/{id}/lecturers",
                new AssignLecturerRequest { UserId = refused, Role = "Lead" }));

            await AssertRefusedAsync(await client.PutAsJsonAsync($"{Root}/departments/{department.Id}", Edit(department.Name, refused)));
            await AssertRefusedAsync(await client.PostAsJsonAsync($"{Root}/departments",
                new DepartmentRequest { FacultyId = department.FacultyId, Code = "MAT", Name = "Mathematics", HeadOfDepartmentUserId = refused }));
        }

        Assert.Empty((await GetAsync<OfferingDetailResponse>(client, $"/offerings/{id}")).Lecturers);
        Assert.Null((await GetAsync<AcademicPage<DepartmentResponse>>(client, "/departments")).Items.Single().HeadOfDepartmentUserId);

        var head = TestStaff.Id(tenant, "active");
        await PostAsync<OfferingDetailResponse>(client, $"/offerings/{id}/lecturers", new AssignLecturerRequest { UserId = head, Role = "Lead" });
        (await client.PutAsJsonAsync($"{Root}/departments/{department.Id}", Edit(department.Name, head))).EnsureSuccessStatusCode();

        // A department keeps working after its head leaves: only a newly chosen head is checked.
        await factory.DeactivateStaffAsync(tenant, "active");
        (await client.PutAsJsonAsync($"{Root}/departments/{department.Id}", Edit("Computing", head))).EnsureSuccessStatusCode();
        var renamed = (await GetAsync<AcademicPage<DepartmentResponse>>(client, "/departments")).Items.Single();
        Assert.Equal(("Computing", head), (renamed.Name, renamed.HeadOfDepartmentUserId));

        DepartmentRequest Edit(string name, string userId)
        {
            return new DepartmentRequest { FacultyId = department.FacultyId, Code = department.Code, Name = name, HeadOfDepartmentUserId = userId };
        }

        static async Task AssertRefusedAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Contains("Choose an active staff member", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task OfferingsNeedALeadLecturerToActivateAndRostersEnrollAndWithdraw()
    {
        var tenant = await RegisterAsync();
        using var client = Client(tenant, AllPermissions);
        await factory.CreateStaffAsync(tenant, "lecturer-1");
        var lecturer = TestStaff.Id(tenant, "lecturer-1");
        var offering = await CreateOfferingAsync(client);
        Assert.Equal("Draft", offering.Offering.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Root + "/offerings", new CreateOfferingRequest
        {
            CourseId = offering.Offering.CourseId,
            TermId = offering.Offering.TermId,
            GroupCode = "a"
        })).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsync($"{Root}/offerings/{offering.Offering.Id}/activate", null)).StatusCode);
        var assigned = await PostAsync<OfferingDetailResponse>(client, $"/offerings/{offering.Offering.Id}/lecturers",
            new AssignLecturerRequest { UserId = lecturer, Role = "Assistant" });

        Assert.Single(assigned.Lecturers);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsync($"{Root}/offerings/{offering.Offering.Id}/activate", null)).StatusCode);
        await PostAsync<OfferingDetailResponse>(client, $"/offerings/{offering.Offering.Id}/lecturers",
            new AssignLecturerRequest { UserId = lecturer, Role = "Lead" });

        var active = await PostAsync<OfferingDetailResponse>(client, $"/offerings/{offering.Offering.Id}/activate", null);
        Assert.Equal("Active", active.Offering.Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await client.DeleteAsync($"{Root}/offerings/{offering.Offering.Id}/lecturers/{lecturer}")).StatusCode);

        var list = await GetAsync<AcademicPage<OfferingResponse>>(client, "/offerings?search=csc");
        var row = Assert.Single(list.Items);
        Assert.Equal(1, row.LecturerCount);
        Assert.Equal("CSC 301", row.CourseCode);

        var roster = $"{Root}/offerings/{offering.Offering.Id}/roster";
        var entry = await PostAsync<RosterEntryResponse>(client, $"/offerings/{offering.Offering.Id}/roster/students",
            new EnrollStudentRequest { RegistrationNumber = " csc/2026/001 ", FullName = "Jane Wanjiru", ProgrammeCode = "bsc-cs" });

        Assert.Equal("CSC/2026/001", entry.RegistrationNumber);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(roster + "/students",
            new EnrollStudentRequest { RegistrationNumber = "CSC/2026/001", FullName = "Jane Wanjiru" })).StatusCode);

        (await client.DeleteAsync($"{roster}/students/{entry.StudentId}")).EnsureSuccessStatusCode();
        var withdrawn = await client.GetFromJsonAsync<AppResponse<AcademicPage<RosterEntryResponse>>>(roster + "?status=Withdrawn");
        Assert.Equal("Withdrawn", Assert.Single(withdrawn!.Data!.Items).Status);
    }

    [Fact]
    public async Task TenantsCannotReadOrChangeEachOthersRecords()
    {
        var tenantA = await RegisterAsync();
        var tenantB = await RegisterAsync();
        using var a = Client(tenantA, AllPermissions);
        using var b = Client(tenantB, AllPermissions);
        var faculty = await CreateAsync<FacultyResponse>(a, "/faculties", new FacultyRequest { Code = "SCI", Name = "Science A" });
        await CreateAsync<FacultyResponse>(b, "/faculties", new FacultyRequest { Code = "SCI", Name = "Science B" });

        Assert.Equal("Science B", Assert.Single((await GetAsync<AcademicPage<FacultyResponse>>(b, "/faculties")).Items).Name);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.PutAsJsonAsync(Root + "/faculties/" + faculty.Id, new FacultyRequest { Code = "SCI", Name = "Hijacked" })).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync(Root + "/faculties/" + faculty.Id)).StatusCode);
        Assert.Equal("Science A", Assert.Single((await GetAsync<AcademicPage<FacultyResponse>>(a, "/faculties")).Items).Name);
    }

    [Fact]
    public async Task PermissionsAndTheModuleEntitlementAreBothRequired()
    {
        var entitled = await RegisterAsync();
        using var viewer = Client(entitled, AcademicRegistryAccess.ViewStructure);
        (await viewer.GetAsync(Root + "/faculties")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden,
            (await viewer.PostAsJsonAsync(Root + "/faculties", new FacultyRequest { Code = "SCI", Name = "Science" })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(Root + "/offerings")).StatusCode);

        var withoutModule = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(withoutModule);
        using var unentitled = Client(withoutModule, AllPermissions);
        Assert.Equal(HttpStatusCode.Forbidden, (await unentitled.GetAsync(Root + "/faculties")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await unentitled.GetAsync(Root + "/terms")).StatusCode);

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "/faculties")).StatusCode);
    }

    internal static async Task<OfferingDetailResponse> CreateOfferingAsync(HttpClient client)
    {
        var faculty = await CreateAsync<FacultyResponse>(client, "/faculties", new FacultyRequest { Code = "SCI", Name = "Science" });
        var department = await CreateAsync<DepartmentResponse>(client, "/departments",
            new DepartmentRequest { FacultyId = faculty.Id, Code = "CSC", Name = "Computer Science" });

        await CreateAsync<ProgrammeResponse>(client, "/programmes",
            new ProgrammeRequest { DepartmentId = department.Id, Code = "BSC-CS", Name = "BSc Computer Science", Level = "Degree", DurationTerms = 8 });

        var course = await CreateAsync<CourseResponse>(client, "/courses",
            new CourseRequest { DepartmentId = department.Id, Code = "CSC 301", Title = "Algorithms", CreditHours = 3 });

        var term = await CreateTermAsync(client, "2026/27 Semester 1", new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 20));
        return await CreateAsync<OfferingDetailResponse>(client, "/offerings",
            new CreateOfferingRequest { CourseId = course.Id, TermId = term.Id, GroupCode = "A" });
    }

    internal static Task<TermResponse> CreateTermAsync(HttpClient client, string name, DateOnly startsOn, DateOnly endsOn)
    {
        return CreateAsync<TermResponse>(client, "/terms", new TermRequest { Name = name, Kind = "Semester", StartsOn = startsOn, EndsOn = endsOn });
    }

    internal static Task<T> CreateAsync<T>(HttpClient client, string path, object body)
    {
        return PostAsync<T>(client, path, body);
    }

    internal static async Task<T> PostAsync<T>(HttpClient client, string path, object? body)
    {
        var response = body is null ? await client.PostAsync(Root + path, null) : await client.PostAsJsonAsync(Root + path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{path}: {(int)response.StatusCode} {text}");
        var payload = await response.Content.ReadFromJsonAsync<AppResponse<T>>();
        return payload!.Data!;
    }

    internal static async Task<T> GetAsync<T>(HttpClient client, string path)
    {
        var payload = await client.GetFromJsonAsync<AppResponse<T>>(Root + path);
        Assert.True(payload!.IsSuccess);
        return payload.Data!;
    }

    internal async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey);
        return tenant;
    }

    internal HttpClient Client(Guid tenant, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", "registry-test-actor");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
    }
}
