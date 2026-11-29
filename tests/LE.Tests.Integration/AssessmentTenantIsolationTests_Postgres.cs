using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class AssessmentTenantIsolationTests_Postgres : AssessmentTenantIsolationTests<PostgreSqlDbFixture>
{
    public AssessmentTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
