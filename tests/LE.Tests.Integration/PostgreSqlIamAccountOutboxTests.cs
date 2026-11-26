using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration;

public sealed class PostgreSqlIamAccountOutboxTests(PostgreSqlDbFixture fixture)
    : IamAccountOutboxProviderTests<PostgreSqlDbFixture>(fixture);
