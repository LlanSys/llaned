using Microsoft.EntityFrameworkCore;
using Npgsql;
using LE.Domain.Shared;

namespace LE.Tests.Integration.TestFixtures;

/// <summary>
/// Provider helpers for shared integration tests. Provider branches sit in <c>db:</c> marker
/// blocks so single-provider forks keep only their own branch.
/// </summary>
internal static class TestDatabaseProvider
{
    /// <summary>Configures a builder for the build's primary provider (<see cref="DatabaseProviders.Supported"/>[0]).</summary>
    public static DbContextOptionsBuilder<TContext> UseTestDatabaseProvider<TContext>(
        this DbContextOptionsBuilder<TContext> builder, string connectionString)
        where TContext : DbContext
    {
        var provider = DatabaseProviders.Supported[0];
        if (DatabaseProviders.Is(provider, DatabaseProviders.PostgreSql))
        {
            builder.UseNpgsql(connectionString);
        }
        return builder;
    }

    /// <summary>Returns the fixture's provider name.</summary>
    public static string ProviderOf(DbFixture fixture)
    {
        if (fixture is PostgreSqlDbFixture)
        {
            return DatabaseProviders.PostgreSql;
        }
        throw Unsupported(fixture);
    }

    /// <summary>Returns the fixture connection string pointed at a different database name.</summary>
    public static string WithDatabase(DbFixture fixture, string database)
    {
        if (fixture is PostgreSqlDbFixture)
        {
            return new NpgsqlConnectionStringBuilder(fixture.GetConnectionString()) { Database = database }.ConnectionString;
        }
        throw Unsupported(fixture);
    }

    public static NotSupportedException Unsupported(DbFixture fixture) =>
        new($"No database provider branch handles fixture '{fixture.GetType().Name}'.");
}
