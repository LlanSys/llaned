using System.Reflection;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Batches.Contracts.Repositories;
using LE.Domain.Features.Intake.Scripts.Contracts.Repositories;
using LE.Domain.Shared;
using LE.Persistence.Common.Configuration;
using LE.Persistence.Common.Interceptors;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Features.Intake.Batches.Repositories;
using LE.Persistence.Features.Intake.Scripts.Repositories;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LE.Persistence.Features.Intake.Extensions;

public static class IntakePersistenceDI
{
    public static IServiceCollection AddIntakePersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("IntakeConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("IntakeConnection (or DefaultConnection) not found.");

        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));
        var dbSettings = (configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>() ?? new DatabaseSettings())
            .EnsureSupported();

        services.TryAddScoped<TenantConnectionInterceptor>();

        void ConfigureDbContextOptions(IServiceProvider provider, DbContextOptionsBuilder options)
        {
            if (dbSettings.Is(DatabaseProviders.PostgreSql))
            {
                options.UseNpgsql(connectionString, pgOptions =>
                {
                    pgOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
                    pgOptions.CommandTimeout(30);
                    pgOptions.MigrationsAssembly(Assembly.GetExecutingAssembly().FullName);
                    pgOptions.MigrationsHistoryTable("__EFMigrationsHistory_Intake");
                }).ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();
            }

            // SQL parameter values are personal data; log them only on an explicit Development opt-in.
            if (LE.Persistence.Common.SensitiveDataLogging.IsEnabled(configuration, environment))
            {
                options.EnableSensitiveDataLogging();
            }

            options.AddInterceptors(provider.GetRequiredService<TenantConnectionInterceptor>());
        }

        if (dbSettings.Is(DatabaseProviders.PostgreSql))
        {
            services.AddDbContext<IntakeDBContext, IntakePostgreSqlDBContext>(ConfigureDbContextOptions);
        }

        services.AddScoped<IIntakeBatchRepository, IntakeBatchRepository>();
        services.AddScoped<IScriptRepository, ScriptRepository>();
        services.AddScoped<IIntakeUnitOfWork, IntakeUnitOfWork>();

        return services;
    }
}
