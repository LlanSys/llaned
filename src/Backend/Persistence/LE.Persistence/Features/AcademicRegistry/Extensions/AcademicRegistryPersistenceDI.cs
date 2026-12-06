using System.Reflection;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Offerings.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Students.Contracts.Repositories;
using LE.Domain.Shared;
using LE.Persistence.Common.Configuration;
using LE.Persistence.Common.Interceptors;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.AcademicRegistry.Offerings.Repositories;
using LE.Persistence.Features.AcademicRegistry.Students.Repositories;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LE.Persistence.Features.AcademicRegistry.Extensions;

public static class AcademicRegistryPersistenceDI
{
    public static IServiceCollection AddAcademicRegistryPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("AcademicRegistryConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("AcademicRegistryConnection (or DefaultConnection) not found.");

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
                    pgOptions.MigrationsHistoryTable("__EFMigrationsHistory_AcademicRegistry");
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
            services.AddDbContext<AcademicRegistryDBContext, AcademicRegistryPostgreSqlDBContext>(ConfigureDbContextOptions);
        }

        services.AddScoped<ICourseOfferingRepository, CourseOfferingRepository>();
        services.AddScoped<IRosterRepository, RosterRepository>();
        services.AddScoped<IAcademicRegistryUnitOfWork, AcademicRegistryUnitOfWork>();

        return services;
    }
}
