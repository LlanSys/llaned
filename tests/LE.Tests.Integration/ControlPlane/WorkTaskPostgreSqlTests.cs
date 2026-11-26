using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.ControlPlane;

public sealed class WorkTaskPostgreSqlTests(PostgreSqlDbFixture fixture) : WorkTaskProviderTests<PostgreSqlDbFixture>(fixture);
