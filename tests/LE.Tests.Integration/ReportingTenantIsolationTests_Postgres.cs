using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class ReportingTenantIsolationTests_Postgres : ReportingTenantIsolationTests<PostgreSqlDbFixture>
{
    public ReportingTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
