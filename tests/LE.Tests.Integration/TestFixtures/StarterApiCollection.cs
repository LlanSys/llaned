using Xunit;
namespace LE.Tests.Integration.TestFixtures;

[CollectionDefinition("Starter API")]
public sealed class StarterApiCollection : ICollectionFixture<LlanEdWebApplicationFactory>;
