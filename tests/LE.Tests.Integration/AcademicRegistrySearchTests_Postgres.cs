using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public sealed class AcademicRegistrySearchTests_Postgres(PostgreSqlDbFixture fixture)
    : AcademicRegistrySearchTests<PostgreSqlDbFixture>(fixture);
