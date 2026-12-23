using System.Reflection;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Batches.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Scripts.Contracts.Repositories;
using LE.Domain.Features.Review.SecondMarkings.Contracts.Repositories;
using LE.Domain.Shared;
using LE.Persistence.Common.Configuration;
using LE.Persistence.Common.Interceptors;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Features.Review.Batches.Repositories;
using LE.Persistence.Features.Review.Offline.Repositories;
using LE.Persistence.Features.Review.Scripts.Repositories;
using LE.Persistence.Features.Review.SecondMarkings.Repositories;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LE.Persistence.Features.Review.Extensions;

public static class ReviewPersistenceDI
{
    public static IServiceCollection AddReviewPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("ReviewConnection")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ReviewConnection (or DefaultConnection) not found.");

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
                    pgOptions.MigrationsHistoryTable("__EFMigrationsHistory_Review");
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
            services.AddDbContext<ReviewDBContext, ReviewPostgreSqlDBContext>(ConfigureDbContextOptions);
        }

        services.AddScoped<IBatchReviewRepository, BatchReviewRepository>();
        services.AddScoped<IScriptReviewRepository, ScriptReviewRepository>();
        services.AddScoped<ISecondMarkingRepository, SecondMarkingRepository>();
        services.AddScoped<IOfflineDeviceRepository, OfflineDeviceRepository>();
        services.AddScoped<IOfflineCheckoutRepository, OfflineCheckoutRepository>();
        services.AddScoped<IOfflineAuditRepository, OfflineAuditRepository>();
        services.AddScoped<IOfflineMarkingBlockRepository, OfflineMarkingBlockRepository>();
        services.AddScoped<IOfflineSyncReceiptRepository, OfflineSyncReceiptRepository>();
        services.AddScoped<IReviewUnitOfWork, ReviewUnitOfWork>();

        return services;
    }
}
