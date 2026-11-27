using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.Features.AcademicRegistry;

[Collection("Starter API")]
public sealed class RosterImportApiTests(LlanEdWebApplicationFactory factory)
{
    private static readonly string AllPermissions = string.Join(',', AcademicRegistryAccess.Permissions);

    [Fact]
    public async Task ImportCreatesEnrollsAndReportsThenReimportUpdatesWithoutDuplicates()
    {
        var api = new AcademicRegistryApiTests(factory);
        var tenant = await api.RegisterAsync();
        using var client = api.Client(tenant, AllPermissions);
        var offering = (await AcademicRegistryApiTests.CreateOfferingAsync(client)).Offering;
        var path = $"/api/v1/academic-registry/offerings/{offering.Id}/roster";
        var first = RosterCsvFormat.Header + "\r\n"
            + "csc/2026/001,Jane Wanjiru,JANE@example.edu,bsc-cs\r\n"
            + "\"CSC/2026/002\",\"Otieno, Brian\",,\r\n"
            + "CSC/2026/003,Amina Hassan,amina@example.edu,BSC-CS\r\n";

        var report = await ImportAsync(client, path, first, withBom: true);
        Assert.True(report.Applied);
        Assert.NotNull(report.ImportId);
        Assert.Equal((3, 3, 0, 3, 0, 0), (report.TotalRows, report.Created, report.Updated, report.Enrolled, report.AlreadyEnrolled, report.Rejected));

        var second = RosterCsvFormat.Header + "\n"
            + "CSC/2026/001,Jane W. Wanjiru,jane@example.edu,BSC-CS\n"
            + "  csc/2026/002 ,Otieno Brian,,\n"
            + "CSC/2026/003,Amina Hassan,amina@example.edu,BSC-CS\n"
            + "CSC/2026/004,New Student,,\n";

        report = await ImportAsync(client, path, second);
        Assert.True(report.Applied);
        Assert.Equal((4, 1, 2, 1, 3), (report.TotalRows, report.Created, report.Updated, report.Enrolled, report.AlreadyEnrolled));

        var roster = await client.GetFromJsonAsync<AppResponse<AcademicPage<RosterEntryResponse>>>(path + "?pageSize=50");
        Assert.Equal(4, roster!.Data!.TotalRecords);
        Assert.Equal("Otieno Brian", roster.Data.Items.Single(item => item.RegistrationNumber == "CSC/2026/002").FullName);
        Assert.Equal("Jane W. Wanjiru", roster.Data.Items.Single(item => item.RegistrationNumber == "CSC/2026/001").FullName);
        Assert.Equal("jane@example.edu", roster.Data.Items.Single(item => item.RegistrationNumber == "CSC/2026/001").Email);

        var imports = await client.GetFromJsonAsync<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>>(path + "/imports");
        Assert.Equal(2, imports!.Data!.Count);
        Assert.All(imports.Data, item => Assert.Equal("registry-test-actor", item.ImportedBy));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AcademicRegistryDBContext>();
        var students = await db.Students.IgnoreQueryFilters().Where(student => student.TenantId == tenant).CountAsync();
        Assert.Equal(4, students);
    }

    [Fact]
    public async Task ARejectedRowLeavesTheRosterUnchangedAndReportsEveryReason()
    {
        var api = new AcademicRegistryApiTests(factory);
        var tenant = await api.RegisterAsync();
        using var client = api.Client(tenant, AllPermissions);
        var offering = (await AcademicRegistryApiTests.CreateOfferingAsync(client)).Offering;
        var path = $"/api/v1/academic-registry/offerings/{offering.Id}/roster";
        var csv = RosterCsvFormat.Header + "\n"
            + "CSC/2026/010,Valid Student,,\n"
            + "csc/2026/010,Repeated Student,,\n"
            + ",Missing Number,,\n"
            + "CSC/2026/011,Bad Email,not-an-email,\n"
            + "CSC/2026/012,Unknown Programme,,NOPE\n"
            + "CSC/2026/013,Too,Many,Columns,Here\n";

        var report = await ImportAsync(client, path, csv);
        Assert.False(report.Applied);
        Assert.Null(report.ImportId);
        Assert.Equal(5, report.Rejected);
        Assert.Equal((6, 0, 0, 0, 0), (report.TotalRows, report.Created, report.Updated, report.Enrolled, report.AlreadyEnrolled));
        Assert.Equal([3, 4, 5, 6, 7], report.RejectedRows.Select(row => row.LineNumber).ToArray());
        Assert.Contains("repeats line 2", report.RejectedRows[0].Reason, StringComparison.Ordinal);

        var roster = await client.GetFromJsonAsync<AppResponse<AcademicPage<RosterEntryResponse>>>(path);
        Assert.Equal(0, roster!.Data!.TotalRecords);
        var imports = await client.GetFromJsonAsync<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>>(path + "/imports");
        Assert.Empty(imports!.Data!);
    }

    [Fact]
    public async Task InvalidFilesAreRefusedAndImportRequiresThePermission()
    {
        var api = new AcademicRegistryApiTests(factory);
        var tenant = await api.RegisterAsync();
        using var client = api.Client(tenant, AllPermissions);
        var offering = (await AcademicRegistryApiTests.CreateOfferingAsync(client)).Offering;
        var path = $"/api/v1/academic-registry/offerings/{offering.Id}/roster";

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostFileAsync(client, path, "Name,Number\nA,B\n", "roster.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostFileAsync(client, path, RosterCsvFormat.Template, "roster.txt")).StatusCode);

        using var viewer = api.Client(tenant, AcademicRegistryAccess.ViewRosters);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostFileAsync(viewer, path, RosterCsvFormat.Template, "roster.csv")).StatusCode);
        var template = await viewer.GetAsync("/api/v1/academic-registry/roster-template");
        template.EnsureSuccessStatusCode();
        Assert.StartsWith(RosterCsvFormat.Header, (await template.Content.ReadAsStringAsync()).TrimStart('﻿'), StringComparison.Ordinal);
    }

    private static async Task<RosterImportReport> ImportAsync(HttpClient client, string path, string csv, bool withBom = false)
    {
        var response = await PostFileAsync(client, path, csv, "roster.csv", withBom);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {text}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<RosterImportReport>>())!.Data!;
    }

    private static async Task<HttpResponseMessage> PostFileAsync(HttpClient client, string path, string csv, string fileName, bool withBom = false)
    {
        var bytes = Encoding.UTF8.GetBytes(csv);

        if (withBom)
        {
            bytes = [.. Encoding.UTF8.GetPreamble(), .. bytes];
        }

        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(file, "File", fileName);
        return await client.PostAsync(path + "/import", form);
    }
}
