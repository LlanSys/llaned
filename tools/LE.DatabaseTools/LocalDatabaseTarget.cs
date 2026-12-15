using System.Net;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using LE.Domain.Shared;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.IAM.DataContext;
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

        foreach (var name in ModuleContext.Discover(provider).Select(context => context.ConnectionName))
        {
            var scopedConnection = configuration.GetConnectionString(name);

            if (scopedConnection is not null && !string.Equals(scopedConnection, connection, StringComparison.Ordinal))
            {
                throw new LocalDatabaseOperationException($"The API overrides {name}. This local workflow requires matching context connections.");
            }
        }

        return new LocalDatabaseTarget(provider, connection);
    }

    public IamDBContext CreateIamContext(TimeProvider clock)
    {
        var iam = ModuleContext.Discover(Provider).Single(context => typeof(IamDBContext).IsAssignableFrom(context.ContextType));
        return (IamDBContext)CreateContext(iam, clock);
    }

    public DbContext CreateContext(ModuleContext module, TimeProvider clock)
    {
        var scope = new MaintenanceScope();
        using var services = new ServiceCollection()
            .AddSingleton(clock)
            .AddSingleton<ICurrentTenantProvider>(scope)
            .AddSingleton<ICurrentActorProvider>(scope)
            .BuildServiceProvider();

        return (DbContext)ActivatorUtilities.CreateInstance(services, module.ContextType, CreateOptions(module));
    }

    private DbContextOptions CreateOptions(ModuleContext module)
    {
        var builderType = typeof(DbContextOptionsBuilder<>).MakeGenericType(module.ContextType);
        var options = (DbContextOptionsBuilder)Activator.CreateInstance(builderType)!;

        if (Is(DatabaseProviders.PostgreSql))
        {
            options.UseNpgsql(_connection, npgsql => npgsql.MigrationsHistoryTable(module.HistoryTable))
                .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

            return options.Options;
        }

        throw new LocalDatabaseOperationException($"Unsupported database provider '{Provider}'.");
    }

    internal static bool IsLoopback(string? host)
    {
        host = host?.Trim('[', ']');
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address);
    }

    private sealed class MaintenanceScope : ICurrentTenantProvider, ICurrentActorProvider
    {
        public Guid TenantId => Guid.Empty;
        public string ActorId => ICurrentActorProvider.SystemActor;
    }
}
