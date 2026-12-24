using System.Net.Http.Headers;
using System.Net.Http.Json;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.TestFixtures;

/// <summary>Fills a workspace with more newer items on another lecturer's offering than pickers used to read.</summary>
internal static class PickerCrowd
{
    public const int Size = 501;

    /// <summary>Opens group B of the same course and term. Nobody is assigned to it.</summary>
    public static async Task<Guid> OtherOfferingAsync(LlanEdWebApplicationFactory factory, Guid tenant, Guid offeringId)
    {
        using var registry = factory.CreateClient();
        registry.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        registry.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        registry.DefaultRequestHeaders.Add("X-Test-UserId", "registry-admin");
        registry.DefaultRequestHeaders.Add("X-Test-Permissions", string.Join(',', AcademicRegistryAccess.Permissions));
        var existing = (await registry.GetFromJsonAsync<AppResponse<OfferingDetailResponse>>($"/api/v1/academic-registry/offerings/{offeringId}"))!.Data!.Offering;
        var other = await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, "/offerings",
            new CreateOfferingRequest { CourseId = existing.CourseId, TermId = existing.TermId, GroupCode = "B" });

        return other.Offering.Id;
    }

    /// <summary>Copies one row of <paramref name="table"/> onto the other offering <see cref="Size"/> times, each newer than the original.</summary>
    public static async Task AddAsync(LlanEdWebApplicationFactory factory, string table, Guid id, Guid offeringId)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().Database;
        var added = 0;
        // <db:PostgreSql>
        var newer = table == "Exams" ? "'CreatedAt', item.\"CreatedAt\"" : "'ReadyAt', item.\"ReadyAt\"";
        var sql = $$"""
            INSERT INTO "{{table}}"
            SELECT (jsonb_populate_record(item, jsonb_build_object(
                'Id', gen_random_uuid(), 'CourseOfferingId', @offering, {{newer}} + number * interval '1 second'))).*
            FROM "{{table}}" item, generate_series(1, @size) number
            WHERE item."Id" = @id
            """;

        added = await database.ExecuteSqlRawAsync(sql, new Npgsql.NpgsqlParameter("offering", offeringId), new Npgsql.NpgsqlParameter("size", Size),
            new Npgsql.NpgsqlParameter("id", id));
        // </db:PostgreSql>
        Assert.Equal(Size, added);
    }
}
