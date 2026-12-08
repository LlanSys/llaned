using System.Net;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Npgsql;
using LE.Domain.Shared;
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
using LE.Persistence.Features.Shared.Migrations.Generators;

namespace LE.DatabaseTools;

internal sealed class LocalDatabaseTarget
{
    private readonly string _connection;

    public LocalDatabaseTarget(string provider, string connection)
    {
        Provider = DatabaseProviders.Normalize(provider);
        string? host = null;
        string? database = null;
        var localAlias = false;
        List<string> reserved = [];

        if (Is(DatabaseProviders.PostgreSql))
        {
            var settings = new NpgsqlConnectionStringBuilder(connection);
            host = settings.Host;
            database = settings.Database;
            reserved.AddRange(["postgres", "template0", "template1"]);
        }

        if (!IsLoopback(host) && !localAlias)
        {
            throw new LocalDatabaseOperationException("Choose a single local database server. Remote database targets are refused.");
        }

        if (string.IsNullOrWhiteSpace(database) || reserved.Contains(database, StringComparer.OrdinalIgnoreCase))
        {
            throw new LocalDatabaseOperationException("Choose an explicit local application database.");
        }

        _connection = connection;
    }

    public string Provider
    {
        get;
    }

    private bool Is(string provider)
    {
        return DatabaseProviders.Is(Provider, provider);
    }

    public static LocalDatabaseTarget ResolveForMigrations(string provider)
    {
        var explicitConnection = Environment.GetEnvironmentVariable("ST_DATABASE_CONNECTION");

        if (!string.IsNullOrWhiteSpace(explicitConnection))
        {
            return new LocalDatabaseTarget(provider, explicitConnection);
        }

        var apiDirectory = Path.GetFullPath("src/Backend/Api/LE.Api");
        var project = Path.Combine(apiDirectory, "LE.Api.csproj");

        if (!File.Exists(project))
        {
            throw new LocalDatabaseOperationException("Run the local database command from the LlanEd repository root.");
        }

        var secretsId = XDocument.Load(project).Descendants("UserSecretsId").FirstOrDefault()?.Value;

        if (string.IsNullOrWhiteSpace(secretsId))
        {
            throw new LocalDatabaseOperationException("The API project must declare a UserSecretsId for local database configuration.");
        }

        using var configuration = (ConfigurationRoot)new ConfigurationBuilder()
            .SetBasePath(apiDirectory)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(secretsId)
            .AddEnvironmentVariables()
            .Build();

        if (!DatabaseProviders.Is(configuration["DatabaseSettings:Provider"], provider))
        {
            throw new LocalDatabaseOperationException("Match -Provider to the API's Development DatabaseSettings:Provider, or select an explicit local database.");
        }

        var connection = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connection) || connection.StartsWith("SET_VIA_", StringComparison.OrdinalIgnoreCase)
            || connection.StartsWith("REPLACE_VIA_", StringComparison.OrdinalIgnoreCase))
        {
            throw new LocalDatabaseOperationException("Set the API's ConnectionStrings:DefaultConnection in user secrets, or set ST_DATABASE_CONNECTION for this process.");
        }

        string[] contextConnections = ["ControlPlaneConnection", "IamConnection", "SharedConnection", "AcademicRegistryConnection", "AssessmentConnection", "IntakeConnection", "GradingConnection", "ReviewConnection", "ReportingConnection"];

        foreach (var name in contextConnections)
        {
            var scopedConnection = configuration.GetConnectionString(name);

            if (scopedConnection is not null && !string.Equals(scopedConnection, connection, StringComparison.Ordinal))
            {
                throw new LocalDatabaseOperationException($"The API overrides {name}. This local workflow requires matching context connections.");
            }
        }

        return new LocalDatabaseTarget(provider, connection);
    }

    public ControlPlaneDBContext CreateControlPlaneContext(TimeProvider clock)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new ControlPlanePostgreSqlDBContext(CreateOptions<ControlPlanePostgreSqlDBContext>("ControlPlane"), clock);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public IamDBContext CreateIamContext(TimeProvider clock)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new IamPostgreSqlDBContext(CreateOptions<IamPostgreSqlDBContext>("IAM"), clock);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public SharedDBContext CreateSharedContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new SharedPostgreSqlDBContext(CreateOptions<SharedPostgreSqlDBContext>("Shared"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public AcademicRegistryDBContext CreateAcademicRegistryContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new AcademicRegistryPostgreSqlDBContext(CreateOptions<AcademicRegistryPostgreSqlDBContext>("AcademicRegistry"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public AssessmentDBContext CreateAssessmentContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new AssessmentPostgreSqlDBContext(CreateOptions<AssessmentPostgreSqlDBContext>("Assessment"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public IntakeDBContext CreateIntakeContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new IntakePostgreSqlDBContext(CreateOptions<IntakePostgreSqlDBContext>("Intake"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public GradingDBContext CreateGradingContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new GradingPostgreSqlDBContext(CreateOptions<GradingPostgreSqlDBContext>("Grading"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public ReviewDBContext CreateReviewContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new ReviewPostgreSqlDBContext(CreateOptions<ReviewPostgreSqlDBContext>("Review"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public ReportingDBContext CreateReportingContext(TimeProvider clock, ICurrentTenantProvider tenant, ICurrentActorProvider actor)
    {
        if (Is(DatabaseProviders.PostgreSql))
        {
            return new ReportingPostgreSqlDBContext(CreateOptions<ReportingPostgreSqlDBContext>("Reporting"), clock, tenant, actor);
        }
        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    public DbContextOptions<TContext> CreateOptions<TContext>(string contextName) where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>();
        var historyTable = "__EFMigrationsHistory_" + contextName;

        if (Is(DatabaseProviders.PostgreSql))
        {
            options.UseNpgsql(_connection, npgsql => npgsql.MigrationsHistoryTable(historyTable))
                .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();
        }

        return options.Options;
    }

    internal static bool IsLoopback(string? host)
    {
        host = host?.Trim('[', ']');
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address);
    }
}
