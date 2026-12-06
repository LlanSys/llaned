using LE.Domain.Shared;
using LE.Persistence.Common.Configuration;
using LE.Persistence.Features.Shared.Migrations.Generators;
using LE.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LE.Persistence.Features.ControlPlane.Auditing.Repositories;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.Persistence.Features.ControlPlane.Tenants.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.ControlPlane.Extensions;

public static class ControlPlanePersistenceDI
{
    public static IServiceCollection AddControlPlanePersistence(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("ControlPlaneConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ControlPlaneConnection (or DefaultConnection) not found.");

        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));
        var dbSettings = (configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>() ?? new DatabaseSettings()).EnsureSupported();

        void ConfigureDbContextOptions(DbContextOptionsBuilder options)
        {
            if (dbSettings.Is(DatabaseProviders.PostgreSql))
            {
                options.UseNpgsql(connectionString, pgOptions =>
                {
                    pgOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
                    pgOptions.CommandTimeout(30);
                    pgOptions.MigrationsAssembly(Assembly.GetExecutingAssembly().FullName);
                    pgOptions.MigrationsHistoryTable("__EFMigrationsHistory_ControlPlane");
                }).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();
            }

            // SQL parameter values are personal data; log them only on an explicit Development opt-in.
            if (LE.Persistence.Common.SensitiveDataLogging.IsEnabled(configuration, environment))
            {
                options.EnableSensitiveDataLogging();
            }
        }

        if (dbSettings.Is(DatabaseProviders.PostgreSql))
        {
            services.AddDbContext<ControlPlaneDBContext, ControlPlanePostgreSqlDBContext>(ConfigureDbContextOptions);
        }

        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IDeploymentStampRepository, DeploymentStampRepository>();
        services.AddScoped<IImpersonationRecordRepository, ImpersonationRecordRepository>();
        services.AddScoped<IControlPlaneUnitOfWork, ControlPlaneUnitOfWork>();

        return services;
    }
}
