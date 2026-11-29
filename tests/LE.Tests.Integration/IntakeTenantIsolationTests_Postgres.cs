using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class IntakeTenantIsolationTests_Postgres : IntakeTenantIsolationTests<PostgreSqlDbFixture>
{
    public IntakeTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
