using LE.DatabaseTools;
using LE.Domain.Shared;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace LE.Tests.Integration;

public sealed class LocalMigrationWorkflowPostgreSqlTests(PostgreSqlDbFixture fixture) : IClassFixture<PostgreSqlDbFixture>
{
    private static readonly string[] ProductModules =
        [.. ModuleContext.Discover(DatabaseProviders.PostgreSql).Where(module => !module.IsPlatform).Select(module => module.Name)];

    [Fact]
    public async Task EnsureAppliesPendingModuleMigrationsAndRerunChangesNothing()
    {
        var target = CreateTarget("LocalRefreshPending");

        // Each product module stops one migration short, so one with a single migration has no history yet.
        foreach (var module in ModuleContext.Discover(target.Provider))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            var migrations = context.Database.GetMigrations().ToArray();
            var applied = module.IsPlatform ? migrations : migrations[..^1];

            if (applied.Length > 0)
            {
                await context.GetService<IMigrator>().MigrateAsync(applied[^1]);
            }
        }

        Assert.Contains("AcademicRegistry", ProductModules);
        Assert.Contains("Reporting", ProductModules);

        foreach (var name in ProductModules)
        {
            Assert.Single(await PendingAsync(target, name));
        }

        Assert.True(await EnsureAsync(target));
        var afterFirstRun = await AppliedAsync(target);
        Assert.All(afterFirstRun, module => Assert.Equal(module.Known, module.Applied));

        Assert.True(await EnsureAsync(target));
        Assert.Equal(afterFirstRun.SelectMany(module => module.Applied), (await AppliedAsync(target)).SelectMany(module => module.Applied));
    }

    [Fact]
    public async Task EnsureCreatesModulesAddedAfterTheDatabase()
    {
        var target = CreateTarget("LocalRefreshNewModule");

        foreach (var module in ModuleContext.Discover(target.Provider).Where(module => module.IsPlatform))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            await context.Database.MigrateAsync();
        }

        Assert.True(await EnsureAsync(target));
        Assert.All(await AppliedAsync(target), module => Assert.Equal(module.Known, module.Applied));
    }

    [Fact]
    public async Task EnsureCreatesEveryContextInAMissingDatabase()
    {
        var target = CreateTarget("LocalRefreshFresh");

        Assert.True(await EnsureAsync(target));
        Assert.All(await AppliedAsync(target), module => Assert.Equal(module.Known, module.Applied));
    }

    [Fact]
    public async Task EnsureRefusesADatabaseWithoutThePlatformHistory()
    {
        var target = CreateTarget("LocalRefreshForeign");
        var module = ModuleContext.Discover(target.Provider).First(candidate => !candidate.IsPlatform);
        await using var context = target.CreateContext(module, TimeProvider.System);
        await context.Database.MigrateAsync();

        Assert.False(await EnsureAsync(target));
    }

    [Fact]
    public async Task AFailedModuleMigrationIsNotReportedAsSuccess()
    {
        var target = CreateTarget("LocalRefreshFailure");
        var modules = ModuleContext.Discover(target.Provider);

        foreach (var module in modules.Where(module => module.IsPlatform))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            await context.Database.MigrateAsync();
        }

        // A module table without its migration history makes the module's first migration collide.
        var registry = modules.Single(module => module.Name == "AcademicRegistry");
        await using var registryContext = target.CreateContext(registry, TimeProvider.System);
        var table = registryContext.Model.GetEntityTypes().First(type => type.GetTableName() is not null);
        var schema = table.GetSchema() ?? "public";
        var createConflict = $"CREATE SCHEMA IF NOT EXISTS \"{schema}\"; CREATE TABLE \"{schema}\".\"{table.GetTableName()}\" (\"Conflict\" int)";
        await registryContext.Database.ExecuteSqlRawAsync(createConflict);

        await Assert.ThrowsAsync<PostgresException>(() => EnsureAsync(target));
        Assert.NotEmpty(await PendingAsync(target, "AcademicRegistry"));
    }

    private LocalDatabaseTarget CreateTarget(string database)
    {
        return new(DatabaseProviders.PostgreSql, TestDatabaseProvider.WithDatabase(fixture, database));
    }

    private static Task<bool> EnsureAsync(LocalDatabaseTarget target)
    {
        return LocalMigrationWorkflow.RunAsync(
            target, TimeProvider.System, apply: true, createMissing: true, CancellationToken.None);
    }

    private static async Task<string[]> PendingAsync(LocalDatabaseTarget target, string name)
    {
        var module = ModuleContext.Discover(target.Provider).Single(candidate => candidate.Name == name);
        await using var context = target.CreateContext(module, TimeProvider.System);
        return [.. await context.Database.GetPendingMigrationsAsync()];
    }

    private static async Task<List<(string[] Known, string[] Applied)>> AppliedAsync(LocalDatabaseTarget target)
    {
        var result = new List<(string[], string[])>();

        foreach (var module in ModuleContext.Discover(target.Provider))
        {
            await using var context = target.CreateContext(module, TimeProvider.System);
            result.Add(([.. context.Database.GetMigrations()], [.. await context.Database.GetAppliedMigrationsAsync()]));
        }

        return result;
    }
}
