using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class GradingTenantIsolationTests_Postgres : GradingTenantIsolationTests<PostgreSqlDbFixture>
{
    public GradingTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
