using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.ControlPlane;

public sealed class PlatformStaffPostgreSqlTests(PostgreSqlDbFixture fixture) : PlatformStaffMigrationTests<PostgreSqlDbFixture>(fixture);
