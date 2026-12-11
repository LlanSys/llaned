using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Features.ControlPlane;
using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.ControlPlane;

public abstract class PlatformStaffMigrationTests<TFixture>(TFixture fixture) : IClassFixture<TFixture> where TFixture : DbFixture
{
    [Fact]
    public async Task UpgradeGrantsOnlyExplicitFullAuthorityStaffAndCreatesAuditStore()
    {
        var name = $"StaffMigration_{Guid.CreateVersion7():N}";
        var connection = TestDatabaseProvider.WithDatabase(fixture, name);
        IamDBContext? created = null;

        if (fixture is PostgreSqlDbFixture)
        {
            created = new IamPostgreSqlDBContext(new DbContextOptionsBuilder<IamPostgreSqlDBContext>().UseNpgsql(connection).Options, TimeProvider.System);
        }
        await using IamDBContext db = created ?? throw TestDatabaseProvider.Unsupported(fixture);
        var migrations = db.Database.GetMigrations().ToArray();
        var previous = Array.FindIndex(migrations, m => m.EndsWith("_EnforceTenantAccountAdmission", StringComparison.Ordinal));
        await db.GetService<IMigrator>().MigrateAsync(migrations[previous]);
        var cases = new[]
        {
            "full",
            "limited",
            "role-label-only",
            "inactive",
            "foreign",
            "proxy"
        };

        var accounts = cases.ToDictionary(k => k, k => AppUser.CreateSystemUser(
            DateTimeOffset.UnixEpoch,
            k == "foreign" ? Guid.CreateVersion7() : Tenant.PlatformTenantId,
            k,
            k + "@example.test",
            "fixture"
        ));

        foreach (var (kind, user) in accounts)
        {
            user.NormalizedUserName = kind.ToUpperInvariant();
            user.NormalizedEmail = user.Email!.ToUpperInvariant();
            user.IsActive = kind != "inactive";
            user.EmailConfirmed = true;

            if (kind == "proxy")
            {
                user.MarkAsSupportProxy();
            }

            db.Users.Add(user);

            if (kind != "role-label-only")
            {
                db.UserClaims.Add(new IdentityUserClaim<string> { UserId = user.Id, ClaimType = PlatformAccess.StaffClaim, ClaimValue = "true" });
            }

            foreach (var key in PlatformPermissions.All.Where(k => k != PlatformPermissions.ViewPlatformStaff && k != PlatformPermissions.ManagePlatformStaff))
            {
                if (kind == "limited" && key != PlatformPermissions.ViewKyc)
                {
                    continue;
                }

                db.UserClaims.Add(new IdentityUserClaim<string> { UserId = user.Id, ClaimType = "permission", ClaimValue = key });
            }
        }

        var managed = new AppRole
        {
            Id = Guid.CreateVersion7().ToString(),
            TenantId = Tenant.PlatformTenantId,
            Name = "Tenant Administrator",
            NormalizedName = "TENANT ADMINISTRATOR",
            TemplateKey = "iam-administrator"
        };

        var copied = new AppRole
        {
            Id = Guid.CreateVersion7().ToString(),
            TenantId = Tenant.PlatformTenantId,
            Name = "Copied Admin",
            NormalizedName = "COPIED ADMIN",
            TemplateKey = "iam-administrator"
        };

        // The default workspace has the review module; the foreign one does not, so its role must keep only what it can use.
        var lecturer = new AppRole
        {
            Id = Guid.CreateVersion7().ToString(),
            TenantId = Tenant.PlatformTenantId,
            Name = "Grading Lecturer",
            NormalizedName = "GRADING LECTURER",
            TemplateKey = "grading-lecturer"
        };

        var foreignLecturer = new AppRole
        {
            Id = Guid.CreateVersion7().ToString(),
            TenantId = Guid.CreateVersion7(),
            Name = "Grading Lecturer",
            NormalizedName = "GRADING LECTURER",
            TemplateKey = "grading-lecturer"
        };

        db.Roles.AddRange(managed, copied, lecturer, foreignLecturer);

        // The fixture writes the old schema with today's model; columns added by later migrations (StudentAccounts,
        // AddInvitedLecturerRoles) exist only for this insert and are removed again so the upgrade adds them as it
        // would in production.
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Users\" ADD COLUMN \"StudentId\" uuid NULL");
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Roles\" ADD COLUMN \"GivenToInvitedLecturers\" boolean NOT NULL DEFAULT FALSE");
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Users\" DROP COLUMN \"StudentId\"");
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Roles\" DROP COLUMN \"GivenToInvitedLecturers\"");
        await db.Database.MigrateAsync();
        var settingsGrants = await db.RoleClaims.Where(c => c.ClaimType == "permission" && c.ClaimValue!.StartsWith("tenant-settings.")).ToArrayAsync();
        Assert.Equal(4, settingsGrants.Length);
        Assert.All(settingsGrants, c => Assert.Equal(managed.Id, c.RoleId));
        var reviewGrants = await db.RoleClaims.Where(c => c.ClaimType == "permission" && c.ClaimValue!.StartsWith("review.")).ToArrayAsync();
        Assert.Equal(
            ["review.manage-all", "review.mark", "review.moderate", "review.release", "review.view"],
            reviewGrants.Where(c => c.RoleId == managed.Id).Select(c => c.ClaimValue!).Order(StringComparer.Ordinal));

        Assert.Equal(
            ["review.mark", "review.release", "review.view"],
            reviewGrants.Where(c => c.RoleId == lecturer.Id).Select(c => c.ClaimValue!).Order(StringComparer.Ordinal));

        Assert.DoesNotContain(reviewGrants, c => c.RoleId == copied.Id || c.RoleId == foreignLecturer.Id);
        var reportingGrants = await db.RoleClaims.Where(c => c.ClaimType == "permission" && c.ClaimValue!.StartsWith("reporting.")).ToArrayAsync();
        Assert.Equal(
            ["reporting.issue", "reporting.manage-all", "reporting.settings", "reporting.view"],
            reportingGrants.Where(c => c.RoleId == managed.Id).Select(c => c.ClaimValue!).Order(StringComparer.Ordinal));

        Assert.Equal(
            ["reporting.issue", "reporting.view"],
            reportingGrants.Where(c => c.RoleId == lecturer.Id).Select(c => c.ClaimValue!).Order(StringComparer.Ordinal));

        Assert.DoesNotContain(reportingGrants, c => c.RoleId == copied.Id || c.RoleId == foreignLecturer.Id);
        var signInGrants = await db.RoleClaims.Where(c => c.ClaimType == "permission" && c.ClaimValue!.StartsWith("sign_in.")).ToArrayAsync();
        Assert.Equal(["sign_in.manage", "sign_in.view"], signInGrants.Select(c => c.ClaimValue!).Order(StringComparer.Ordinal));
        Assert.All(signInGrants, c => Assert.Equal(managed.Id, c.RoleId));
        var granted = await db.UserClaims.Where(c => c.ClaimType == "permission" && (c.ClaimValue == PlatformPermissions.ViewPlatformStaff || c.ClaimValue == PlatformPermissions.ManagePlatformStaff)).ToArrayAsync();
        Assert.Equal(2, granted.Length);
        Assert.All(granted, c => Assert.Equal(accounts["full"].Id, c.UserId));
        Assert.Empty(await db.PlatformStaffChanges.ToArrayAsync());
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (fixture is PostgreSqlDbFixture)
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(731043, 1)");
        }

        await transaction.RollbackAsync();
    }
}
