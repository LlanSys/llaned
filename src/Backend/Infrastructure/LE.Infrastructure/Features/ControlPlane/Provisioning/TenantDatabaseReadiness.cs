using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Npgsql;
using LE.Application.Features.ControlPlane.Tenants.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Shared;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Persistence.Features.Intake.DataContext;
using LE.Persistence.Features.Grading.DataContext;
using LE.Persistence.Features.Review.DataContext;
using LE.Persistence.Features.Reporting.DataContext;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.Shared.DataContext;
using LE.SharedKernel.Dtos.Common;

namespace LE.Infrastructure.Features.ControlPlane.Provisioning;

internal sealed partial class TenantDatabaseReadiness(
    TimeProvider clock,
    ILogger<TenantDatabaseReadiness> logger) : ITenantDatabaseReadiness
{
    public async Task<AppResponse<bool>> VerifyAsync(
        Guid tenantId,
        string connectionString,
        string provider,
        CancellationToken cancellationToken,
        bool requireIsolated = true)
    {
        try
        {
            await using var iam = CreateIam(connectionString, provider);
            await using var shared = CreateShared(connectionString, provider);
            await using var academicRegistry = CreateAcademicRegistry(connectionString, provider);
            await using var assessment = CreateAssessment(connectionString, provider);
            await using var intake = CreateIntake(connectionString, provider);
            await using var grading = CreateGrading(connectionString, provider);
            await using var review = CreateReview(connectionString, provider);
            await using var reporting = CreateReporting(connectionString, provider);

            foreach (var context in new DbContext[] { iam, shared, academicRegistry, assessment, intake, grading, review, reporting })
            {
                if ((await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
                {
                    return AppResponses.Failure<bool>("Apply all destination workspace migrations before completing this operation.");
                }

                if (requireIsolated && await ContainsForeignWorkspaceAsync(context, tenantId, cancellationToken).ConfigureAwait(false))
                {
                    return AppResponses.Failure<bool>("The destination contains data owned by another workspace.");
                }
            }

            return AppResponses.Success(true);
        }
        catch (Exception exception) when (exception is DbException or ArgumentException or InvalidOperationException)
        {
            LogDestinationUnavailable(logger, exception);
            return AppResponses.Failure<bool>("The destination workspace database could not be verified.");
        }
    }

    private IamDBContext CreateIam(string connection, string provider)
    {

        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            var settings = new NpgsqlConnectionStringBuilder(connection);
            ValidateDatabase(settings.Database, settings.Host);
            return new IamPostgreSqlDBContext(
                new DbContextOptionsBuilder<IamPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_IAM")).Options, clock);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private SharedDBContext CreateShared(string connection, string provider)
    {

        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new SharedPostgreSqlDBContext(
                new DbContextOptionsBuilder<SharedPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Shared")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private AcademicRegistryPostgreSqlDBContext CreateAcademicRegistry(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new AcademicRegistryPostgreSqlDBContext(
                new DbContextOptionsBuilder<AcademicRegistryPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_AcademicRegistry")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private AssessmentPostgreSqlDBContext CreateAssessment(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new AssessmentPostgreSqlDBContext(
                new DbContextOptionsBuilder<AssessmentPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Assessment")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private IntakePostgreSqlDBContext CreateIntake(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new IntakePostgreSqlDBContext(
                new DbContextOptionsBuilder<IntakePostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Intake")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private GradingPostgreSqlDBContext CreateGrading(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new GradingPostgreSqlDBContext(
                new DbContextOptionsBuilder<GradingPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Grading")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private ReviewPostgreSqlDBContext CreateReview(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new ReviewPostgreSqlDBContext(
                new DbContextOptionsBuilder<ReviewPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Review")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private ReportingPostgreSqlDBContext CreateReporting(string connection, string provider)
    {
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            return new ReportingPostgreSqlDBContext(
                new DbContextOptionsBuilder<ReportingPostgreSqlDBContext>()
                    .UseNpgsql(connection, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory_Reporting")).Options,
                clock, null!, null!);
        }

        throw new ArgumentException("Unsupported destination database provider.");
    }

    private static void ValidateDatabase(string? database, string? server)
    {
        string[] reserved =
        [
            "postgres", "template0", "template1",
        ];

        if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(server)
            || reserved.Contains(database, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Choose an explicit workspace database.");
        }
    }

    private static async Task<bool> ContainsForeignWorkspaceAsync(
        DbContext context,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        string Quote(string identifier)
        {
            if (context.Database.IsNpgsql())
            {
                return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
            }
            throw new InvalidOperationException("Unsupported destination database provider.");
        }

        await context.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandTimeout = 30;
        var tenantParameter = command.CreateParameter();
        tenantParameter.ParameterName = "@tenant";
        tenantParameter.Value = tenantId;
        command.Parameters.Add(tenantParameter);
        var platformParameter = command.CreateParameter();
        platformParameter.ParameterName = "@platform";
        platformParameter.Value = Tenant.PlatformTenantId;
        command.Parameters.Add(platformParameter);

        var queries = new List<string>();

        foreach (var entity in context.Model.GetEntityTypes())
        {
            var property = entity.FindProperty("TenantId");
            var table = entity.GetTableName();

            if (property?.ClrType != typeof(Guid) || table is null || entity.BaseType is not null)
            {
                continue;
            }

            var schema = entity.GetSchema();
            var column = property.GetColumnName(StoreObjectIdentifier.Table(table, schema))!;
            var qualified = schema is null ? Quote(table) : Quote(schema) + "." + Quote(table);
            // These shipped metadata tables contain platform defaults in a freshly migrated database.
            var platformDefaults = table is "MenuItems" or "MenuIcons" or "MenuPlacements" or "MenuRoutes"
                or "Permissions" or "PermissionActions" or "PermissionContexts" or "PermissionResources" or "EmailTemplates";

            queries.Add("SELECT 1 FROM " + qualified + " WHERE " + Quote(column) + " <> @tenant"
                + (platformDefaults ? " AND " + Quote(column) + " <> @platform" : string.Empty));
        }

        if (queries.Count == 0)
        {
            return false;
        }

        command.CommandText = "SELECT CASE WHEN EXISTS (" + string.Join(" UNION ALL ", queries) + ") THEN 1 ELSE 0 END";
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture) == 1;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Destination workspace database verification failed.")]
    private static partial void LogDestinationUnavailable(ILogger logger, Exception exception);
}
