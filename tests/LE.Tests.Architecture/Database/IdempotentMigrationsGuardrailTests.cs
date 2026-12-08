using LE.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.AcademicRegistry.Extensions;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Persistence.Features.Assessment.Extensions;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Features.Intake.Extensions;
using LE.Persistence.Features.Grading.DataContext;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Features.Reporting.DataContext;
using LE.Persistence.Features.Grading.Extensions;
using LE.Persistence.Features.Review.Extensions;
using LE.Persistence.Features.Reporting.Extensions;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.Persistence.Features.ControlPlane.Extensions;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.IAM.Extensions;
using LE.Persistence.Features.Shared.DataContext;
using LE.Persistence.Features.Shared.Extensions;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;
using Microsoft.Extensions.FileProviders;

namespace LE.Tests.Architecture.Database;

[Trait("Category", "Guardrail")]
public class IdempotentMigrationsGuardrailTests
{

    [Theory]
    [InlineData(typeof(SharedPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(IamPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(ControlPlanePostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(AcademicRegistryPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(AssessmentPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(IntakePostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(GradingPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(ReviewPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    [InlineData(typeof(ReportingPostgreSqlDBContext), typeof(IdempotentNpgsqlMigrationsSqlGenerator))]
    public void PostgreSqlContexts_ShouldUseIdempotentMigrationsGenerator(Type contextType, Type expectedGeneratorType)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        var config = BuildConfiguration("PostgreSql");

        var env = new DummyHostEnvironment();

        services.AddSharedPersistence(config, env);
        services.AddIamPersistence(config, env);
        services.AddControlPlanePersistence(config, env);
        services.AddAcademicRegistryPersistence(config, env);
        services.AddAssessmentPersistence(config, env);
        services.AddIntakePersistence(config, env);
        services.AddGradingPersistence(config, env);
        services.AddReviewPersistence(config, env);
        services.AddReportingPersistence(config, env);

        services.AddScoped<ICurrentTenantProvider, DummyTenantProvider>();
        services.AddScoped<ICurrentActorProvider, DummyActorProvider>();
        services.AddLogging();

        using var provider = services.BuildServiceProvider();
        using var context = (DbContext)provider.GetRequiredService(contextType);

        var generator = context.Database.GetService<IMigrationsSqlGenerator>();
        Assert.IsType(expectedGeneratorType, generator);

        var historySql = context.GetService<IHistoryRepository>().GetCreateIfNotExistsScript();
        Assert.Contains("CREATE TABLE IF NOT EXISTS", historySql, StringComparison.Ordinal);
        Assert.DoesNotContain("IF NOT EXISTS IF NOT EXISTS", historySql, StringComparison.Ordinal);
    }

    private static IConfiguration BuildConfiguration(string provider)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "ConnectionStrings:DefaultConnection", "Server=.;Database=dummy;Integrated Security=true" },
                { "DatabaseSettings:Provider", provider }
            })
            .Build();
    }

    private sealed class DummyHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "BT";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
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
