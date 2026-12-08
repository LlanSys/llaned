using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.Features.IAM;

public sealed class SignInBindingPostgreSqlTests(PostgreSqlDbFixture fixture) : SignInBindingProviderTests<PostgreSqlDbFixture>(fixture);
