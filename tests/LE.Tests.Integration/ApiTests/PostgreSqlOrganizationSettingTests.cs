using LE.Tests.Integration.TestFixtures;
namespace LE.Tests.Integration.ApiTests;

public sealed class PostgreSqlOrganizationSettingTests(PostgreSqlDbFixture fixture) : OrganizationSettingProviderTests<PostgreSqlDbFixture>(fixture);
