using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public sealed class TenantDatabasePostgreSqlReadinessTests(PostgreSqlDbFixture fixture)
    : TenantDatabaseReadinessTests<PostgreSqlDbFixture>(fixture);
