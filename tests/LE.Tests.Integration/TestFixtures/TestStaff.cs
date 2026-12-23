using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Features.IAM.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.TestFixtures;

/// <summary>
/// Active staff accounts for tests that assign lecturers or heads of department. Account identifiers are global, so each
/// workspace gets its own identifier for a name.
/// </summary>
internal static class TestStaff
{
    public static string Id(Guid tenant, string name)
    {
        return $"{name}-{tenant:N}";
    }

    /// <summary>Creates the accounts that don't exist yet, so a workspace can be seeded more than once.</summary>
    public static async Task CreateStaffAsync(this LlanEdWebApplicationFactory factory, Guid tenant, params string[] names)
    {
        await using var iam = OpenIam(factory);

        foreach (var id in names.Select(name => Id(tenant, name)))
        {
            if (await iam.Users.IgnoreQueryFilters().AnyAsync(user => user.Id == id))
            {
                continue;
            }

            var user = AppUser.CreateAccount(DateTimeOffset.UnixEpoch, tenant, id, "Test", "Lecturer", $"{id}@example.test", null, "fixture");
            user.Id = id;
            user.IsActive = true;
            iam.Users.Add(user);
        }

        await iam.SaveChangesAsync();
    }

    public static async Task<string> CreateStudentAsync(this LlanEdWebApplicationFactory factory, Guid tenant)
    {
        await using var iam = OpenIam(factory);
        var user = AppUser.CreateStudentAccount(DateTimeOffset.UnixEpoch, tenant, Guid.CreateVersion7(), "Jane Wanjiru",
            $"student-{tenant:N}@example.test", "fixture");

        user.IsActive = true;
        iam.Users.Add(user);
        await iam.SaveChangesAsync();
        return user.Id;
    }

    public static async Task DeactivateStaffAsync(this LlanEdWebApplicationFactory factory, Guid tenant, string name)
    {
        await using var iam = OpenIam(factory);
        var id = Id(tenant, name);
        var user = await iam.Users.IgnoreQueryFilters().SingleAsync(item => item.Id == id);
        user.IsActive = false;
        await iam.SaveChangesAsync();
    }

    private static IamPostgreSqlDBContext OpenIam(LlanEdWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<IamDBContext>().Database.GetConnectionString()!;
        return new IamPostgreSqlDBContext(new DbContextOptionsBuilder<IamPostgreSqlDBContext>().UseNpgsql(connection).Options, TimeProvider.System);
    }
}
