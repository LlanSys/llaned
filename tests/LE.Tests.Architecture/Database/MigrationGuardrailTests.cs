using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Features.Grading.DataContext;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Features.Reporting.DataContext;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.Shared.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LE.Tests.Architecture.Database;

[Trait("Category", "Guardrail")]
public class MigrationGuardrailTests
{

    [Fact]
    public void IamPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<IamPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }


    [Fact]
    public void SharedPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<SharedPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }




    [Fact]
    public void ControlPlanePostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<ControlPlanePostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void AcademicRegistryPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<AcademicRegistryPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void AssessmentPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<AssessmentPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void IntakePostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<IntakePostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void GradingPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<GradingPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void ReviewPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<ReviewPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    [Fact]
    public void ReportingPostgreSql_ShouldNotHavePendingModelChanges()
    {
        AssertNoPendingModelChanges<ReportingPostgreSqlDBContext>(options => options.UseNpgsql("Host=localhost;Database=dummy;Username=postgres;Password=postgres"));
    }

    private static void AssertNoPendingModelChanges<TContext>(Action<DbContextOptionsBuilder> configureOptions) where TContext : DbContext
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<TContext>(configureOptions);

        // Register mock providers to satisfy constructor dependencies for various DbContexts
        services.AddScoped<ICurrentTenantProvider, DummyTenantProvider>();
        services.AddScoped<ICurrentActorProvider, DummyActorProvider>();
        // Add a generic logger just in case
        services.AddLogging();

        using var provider = services.BuildServiceProvider();
        using var context = provider.GetRequiredService<TContext>();

        bool hasPendingChanges = context.Database.HasPendingModelChanges();

        Assert.False(hasPendingChanges, $"The model for {typeof(TContext).Name} has changed since the last migration. Please run 'dotnet ef migrations add' to generate a new migration.");
    }

    private sealed class DummyTenantProvider : ICurrentTenantProvider
    {
        public Guid TenantId => Guid.Empty;
    }

    private sealed class DummyActorProvider : ICurrentActorProvider
    {
        public string ActorId => "System";
    }
}
