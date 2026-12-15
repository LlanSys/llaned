using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public sealed class TenantKeyCaseTests_PostgreSql(PostgreSqlDbFixture fixture) : TenantKeyCaseTests<PostgreSqlDbFixture>(fixture);
