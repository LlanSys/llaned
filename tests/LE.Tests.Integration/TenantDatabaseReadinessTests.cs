using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using LE.Domain.Shared;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.ControlPlane.Tenants.Commands;
using LE.Application.Features.ControlPlane.Tenants.Contracts;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Features.ControlPlane.Tenants.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Contracts.Implementations.Common;
using LE.Persistence.Common.Interceptors;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.Persistence.Features.ControlPlane.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Infrastructure.Features.ControlPlane.Provisioning;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Features.Grading.DataContext;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Features.Reporting.DataContext;
using LE.Persistence.Features.Shared.DataContext;
using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public abstract class TenantDatabaseReadinessTests<TFixture>(TFixture fixture) : IClassFixture<TFixture>
    where TFixture : DbFixture
{

    [Fact]
    public async Task SuspendedCutoverAndRollbackRouteToVerifiedDataWithoutAffectingTheOtherWorkspace()
    {
        var providerName = TestDatabaseProvider.ProviderOf(fixture);
        var sourceName = "source_" + Guid.CreateVersion7().ToString("N");
        var targetName = "target_" + Guid.CreateVersion7().ToString("N");
        var sourceConnection = TestDatabaseProvider.WithDatabase(fixture, sourceName);
        var targetConnection = TestDatabaseProvider.WithDatabase(fixture, targetName);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = sourceConnection,
            ["DatabaseSettings:Provider"] = providerName
        }).Build();

        var tenantId = Guid.CreateVersion7();
        var otherId = Guid.CreateVersion7();
        var current = Substitute.For<ICurrentTenantProvider>();
        current.TenantId.Returns(tenantId);
        var actor = Substitute.For<ICurrentActorProvider>();
        actor.ActorId.Returns("fixture");
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);
        var encryption = Substitute.For<IEncryptionService>();
        encryption.Encrypt(Arg.Any<string>()).Returns(call => "protected:" + call.Arg<string>());
        encryption.Decrypt(Arg.Any<string>()).Returns(call => call.Arg<string>()[10..]);

        var collection = new ServiceCollection().AddLogging()
            .AddSingleton(TimeProvider.System).AddSingleton(current).AddSingleton(actor).AddSingleton(encryption)
            .AddScoped<ITenantDatabaseReadiness, TenantDatabaseReadiness>()
            .AddScoped<ITenantConnectionResolver, TenantConnectionResolver>()
            .AddMediatR(options => options.RegisterServicesFromAssemblyContaining<MigrateTenantStampCommand>());

        collection.AddControlPlanePersistence(configuration, environment);
        await using var services = collection.BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var control = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        await control.Database.MigrateAsync();
        var targetStamp = new DeploymentStamp
        {
            Name = "isolated",
            TargetResourceGroup = "fixture",
            CreatedBy = "fixture",
            IsolationTier = IsolationTier.Isolated,
            DatabaseProvider = providerName
        };

        control.DeploymentStamps.Add(targetStamp);
        var pooledStamp = await control.DeploymentStamps.SingleAsync();
        pooledStamp.DatabaseProvider = providerName;
        var tenant = new Tenant
        {
            Id = tenantId,
            Identifier = "cutover",
            DisplayName = "Cutover",
            HostName = "cutover.invalid",
            CreatedBy = "fixture",
            DeploymentStampId = pooledStamp.Id,
            DatabaseProvider = providerName,
            DatabaseConnectionString = encryption.Encrypt(sourceConnection)
        };

        tenant.Approve("fixture", DateTimeOffset.UnixEpoch, "review");
        tenant.MarkAsActive();
        var other = new Tenant
        {
            Id = otherId,
            Identifier = "untouched",
            DisplayName = "Untouched",
            HostName = "untouched.invalid",
            CreatedBy = "fixture",
            DeploymentStampId = pooledStamp.Id
        };

        other.Approve("fixture", DateTimeOffset.UnixEpoch, "review");
        other.MarkAsActive();
        control.Tenants.AddRange(tenant, other);
        await control.SaveChangesAsync();

        await using var source = CreateIam(sourceConnection, providerName);
        await using var target = CreateIam(targetConnection, providerName);
        await source.Database.MigrateAsync();
        await target.Database.MigrateAsync();
        await using var shared = CreateShared(targetConnection, providerName);
        await shared.Database.MigrateAsync();
        await MigrateAcademicRegistryAsync(targetConnection);
        await using var sourceShared = CreateShared(sourceConnection, providerName);
        await sourceShared.Database.MigrateAsync();
        await MigrateAcademicRegistryAsync(sourceConnection);
        source.Users.Add(AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, tenantId, "owner", "owner@example.test", "fixture"));
        source.Users.Add(AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, otherId, "other", "other@example.test", "fixture"));
        await source.SaveChangesAsync();
        target.Users.Add(await source.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(user => user.TenantId == tenantId));
        await target.SaveChangesAsync();

        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var move = new MigrateTenantStampCommand(tenantId, targetStamp.Id, targetConnection, "https://isolated.example.test/");
        Assert.False((await sender.Send(move)).IsSuccess);
        Assert.Equal(pooledStamp.Id, tenant.DeploymentStampId);
        tenant.Suspend();
        await control.SaveChangesAsync();
        Assert.False((await sender.Send(move with
        {
            NewDatabaseConnectionString = sourceConnection
        })).IsSuccess);

        Assert.Equal(pooledStamp.Id, tenant.DeploymentStampId);
        Assert.True((await sender.Send(move)).IsSuccess);
        Assert.Equal("https://isolated.example.test", tenant.ClientOrigin);
        var competitor = new Tenant
        {
            Identifier = "competitor",
            DisplayName = "Competitor",
            HostName = "competitor.invalid",
            CreatedBy = "fixture",
            DeploymentStampId = targetStamp.Id,
            ExclusiveStampId = targetStamp.Id
        };

        control.Tenants.Add(competitor);
        await Assert.ThrowsAsync<DbUpdateException>(() => control.SaveChangesAsync());
        control.Entry(competitor).State = EntityState.Detached;
        tenant.Reactivate(TimeProvider.System.GetUtcNow());
        await control.SaveChangesAsync();

        await using (var routedScope = services.CreateAsyncScope())
        {
            await using var routed = CreateIam(sourceConnection, providerName, current,
                new TenantConnectionInterceptor(routedScope.ServiceProvider));

            Assert.Equal("owner", (await routed.Users.SingleAsync()).UserName);

            Assert.Equal(targetName, routed.Database.GetDbConnection().Database);
        }
        Assert.Equal("other", (await source.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(user => user.TenantId == otherId)).UserName);
        tenant.Suspend();
        await control.SaveChangesAsync();
        Assert.True((await sender.Send(new MigrateTenantStampCommand(tenantId, pooledStamp.Id, sourceConnection, "https://pooled.example.test"))).IsSuccess);
        tenant.Reactivate(TimeProvider.System.GetUtcNow());
        await control.SaveChangesAsync();

        await using (var routedScope = services.CreateAsyncScope())
        {
            await using var routed = CreateIam(targetConnection, providerName, current,
                new TenantConnectionInterceptor(routedScope.ServiceProvider));

            Assert.Equal("owner", (await routed.Users.SingleAsync()).UserName);
            Assert.Equal(sourceName, routed.Database.GetDbConnection().Database);
        }
        Assert.Equal("https://pooled.example.test", tenant.ClientOrigin);
        Assert.Equal(2, await source.Users.IgnoreQueryFilters().CountAsync());
        Assert.Single(await target.Users.IgnoreQueryFilters().ToArrayAsync());
    }

    private static IamDBContext CreateIam(string connection, string provider,
        ICurrentTenantProvider? tenant = null, TenantConnectionInterceptor? interceptor = null)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            var options = new DbContextOptionsBuilder<IamPostgreSqlDBContext>()
                .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_IAM"));

            if (interceptor is not null)
            {
                options.AddInterceptors(interceptor);
            }
            return new IamPostgreSqlDBContext(options.Options, TimeProvider.System, tenant);
        }
        throw new NotSupportedException(provider);
    }

    private static async Task MigrateAcademicRegistryAsync(string connection)
    {
        await using var context = new AcademicRegistryPostgreSqlDBContext(new DbContextOptionsBuilder<AcademicRegistryPostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_AcademicRegistry")).Options,
            TimeProvider.System, null!, null!);

        await context.Database.MigrateAsync();
        await using var assessment = new AssessmentPostgreSqlDBContext(new DbContextOptionsBuilder<AssessmentPostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Assessment")).Options,
            TimeProvider.System, null!, null!);

        await assessment.Database.MigrateAsync();
        await using var intake = new IntakePostgreSqlDBContext(new DbContextOptionsBuilder<IntakePostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Intake")).Options,
            TimeProvider.System, null!, null!);

        await intake.Database.MigrateAsync();
        await using var grading = new GradingPostgreSqlDBContext(new DbContextOptionsBuilder<GradingPostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Grading")).Options,
            TimeProvider.System, null!, null!);

        await grading.Database.MigrateAsync();
        await using var review = new ReviewPostgreSqlDBContext(new DbContextOptionsBuilder<ReviewPostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Review")).Options,
            TimeProvider.System, null!, null!);

        await review.Database.MigrateAsync();
        await using var reporting = new ReportingPostgreSqlDBContext(new DbContextOptionsBuilder<ReportingPostgreSqlDBContext>()
            .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Reporting")).Options,
            TimeProvider.System, null!, null!);

        await reporting.Database.MigrateAsync();
    }

    private static SharedDBContext CreateShared(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new SharedPostgreSqlDBContext(new DbContextOptionsBuilder<SharedPostgreSqlDBContext>()
                .UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Shared")).Options, TimeProvider.System, null!, null!);
        }
        throw new NotSupportedException(provider);
    }

    [Fact]
    public async Task DestinationRequiresCurrentSchemasAndExcludesAnotherWorkspacesData()
    {
        var database = "readiness_" + Guid.CreateVersion7().ToString("N");
        var connection = TestDatabaseProvider.WithDatabase(fixture, database);
        var provider = TestDatabaseProvider.ProviderOf(fixture);
        var tenant = Guid.CreateVersion7();
        using var logs = LoggerFactory.Create(builder => builder.AddConsole());
        var readiness = new TenantDatabaseReadiness(TimeProvider.System, logs.CreateLogger<TenantDatabaseReadiness>());
        Assert.False((await readiness.VerifyAsync(tenant, connection, provider, CancellationToken.None)).IsSuccess);

        IamDBContext? iamCreated = null;

        if (fixture is PostgreSqlDbFixture)
        {
            iamCreated = new IamPostgreSqlDBContext(new DbContextOptionsBuilder<IamPostgreSqlDBContext>().UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_IAM")).Options, TimeProvider.System);
        }
        await using IamDBContext iam = iamCreated ?? throw TestDatabaseProvider.Unsupported(fixture);
        SharedDBContext? sharedCreated = null;

        if (fixture is PostgreSqlDbFixture)
        {
            sharedCreated = new SharedPostgreSqlDBContext(new DbContextOptionsBuilder<SharedPostgreSqlDBContext>().UseNpgsql(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Shared")).Options, TimeProvider.System, null!, null!);
        }
        await using SharedDBContext shared = sharedCreated ?? throw TestDatabaseProvider.Unsupported(fixture);
        await iam.Database.MigrateAsync();
        Assert.False((await readiness.VerifyAsync(tenant, connection, provider, CancellationToken.None)).IsSuccess);
        await shared.Database.MigrateAsync();
        await MigrateAcademicRegistryAsync(connection);
        var verified = await readiness.VerifyAsync(tenant, connection, provider, CancellationToken.None);
        Assert.True(verified.IsSuccess, verified.Message);

        iam.Users.Add(AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, tenant, "owned", "owned@example.test", "fixture"));
        await iam.SaveChangesAsync();
        Assert.True((await readiness.VerifyAsync(tenant, connection, provider, CancellationToken.None)).IsSuccess);
        iam.Users.Add(AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, Guid.CreateVersion7(), "foreign", "foreign@example.test", "fixture"));
        await iam.SaveChangesAsync();
        Assert.False((await readiness.VerifyAsync(tenant, connection, provider, CancellationToken.None)).IsSuccess);
        Assert.Equal(2, await iam.Users.IgnoreQueryFilters().CountAsync());
    }
}
