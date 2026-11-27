using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class AcademicRegistryTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<AcademicRegistryDBContext> _options;

    protected AcademicRegistryTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        var builder = new DbContextOptionsBuilder<AcademicRegistryDBContext>();

        if (fixture is PostgreSqlDbFixture)
        {
            builder.UseNpgsql(fixture.GetConnectionString());
        }

        _options = builder.Options;
    }

    [Fact]
    public async Task QueriesReturnOnlyTheCurrentTenantsRecordsAndCodesDoNotCollideAcrossTenants()
    {
        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();
        var tenant = new TestTenantProvider { TenantId = tenantA };
        var actor = new TestActorProvider();

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            context.Faculties.Add(Faculty.Create("sci", "Science A"));
            context.Students.Add(Student.Create("reg/001", "Student A", null, null));
            await context.SaveChangesAsync();
        }

        tenant.TenantId = tenantB;

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            context.Faculties.Add(Faculty.Create("SCI", "Science B"));
            context.Students.Add(Student.Create("REG/001", "Student B", null, null));
            await context.SaveChangesAsync();
        }

        tenant.TenantId = tenantA;

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var faculty = Assert.Single(await context.Faculties.ToListAsync());
            Assert.Equal("Science A", faculty.Name);
            Assert.Equal(tenantA, faculty.TenantId);
            Assert.Equal("TestActor", faculty.CreatedBy);
            Assert.Equal("Student A", Assert.Single(await context.Students.ToListAsync()).FullName);
        }

        tenant.TenantId = tenantB;

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Equal("Science B", Assert.Single(await context.Faculties.ToListAsync()).Name);
            Assert.Equal("Student B", Assert.Single(await context.Students.ToListAsync()).FullName);
        }
    }

    [Fact]
    public async Task ArchivedRecordsAreHiddenAndReleaseTheirCode()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var faculty = Faculty.Create("ENG", "Engineering");
            context.Faculties.Add(faculty);
            await context.SaveChangesAsync();
            context.Faculties.Remove(faculty);
            await context.SaveChangesAsync();
        }

        await using (var context = new AcademicRegistryDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Empty(await context.Faculties.ToListAsync());
            context.Faculties.Add(Faculty.Create("eng", "Engineering again"));
            await context.SaveChangesAsync();
            context.Faculties.Add(Faculty.Create("ENG ", "Duplicate"));
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
    }

    private sealed class TestTenantProvider : ICurrentTenantProvider
    {
        public Guid TenantId
        {
            get; set;
        }
    }

    private sealed class TestActorProvider : ICurrentActorProvider
    {
        public string ActorId => "TestActor";
    }
}
