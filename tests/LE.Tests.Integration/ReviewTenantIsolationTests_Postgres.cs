using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class ReviewTenantIsolationTests_Postgres : ReviewTenantIsolationTests<PostgreSqlDbFixture>
{
    public ReviewTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
