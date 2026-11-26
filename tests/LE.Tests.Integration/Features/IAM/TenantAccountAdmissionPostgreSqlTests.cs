using LE.Tests.Integration.TestFixtures;
namespace LE.Tests.Integration.Features.IAM;
public sealed class TenantAccountAdmissionPostgreSqlTests(PostgreSqlDbFixture fixture) : TenantAccountAdmissionProviderTests<PostgreSqlDbFixture>(fixture);
