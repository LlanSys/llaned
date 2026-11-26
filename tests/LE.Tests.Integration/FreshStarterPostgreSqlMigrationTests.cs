using LE.Tests.Integration.TestFixtures;
namespace LE.Tests.Integration;

public sealed class FreshStarterPostgreSqlMigrationTests(PostgreSqlDbFixture fixture) : FreshStarterMigrationTests<PostgreSqlDbFixture>(fixture);
