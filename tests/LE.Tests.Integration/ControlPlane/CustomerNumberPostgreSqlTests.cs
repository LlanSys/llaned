using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.ControlPlane;

public sealed class CustomerNumberPostgreSqlTests(PostgreSqlDbFixture fixture) : CustomerNumberTests<PostgreSqlDbFixture>(fixture);
