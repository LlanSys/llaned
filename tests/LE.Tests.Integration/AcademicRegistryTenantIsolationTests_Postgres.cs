using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public class AcademicRegistryTenantIsolationTests_Postgres : AcademicRegistryTenantIsolationTests<PostgreSqlDbFixture>
{
    public AcademicRegistryTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture)
        : base(fixture)
    {
    }
}
