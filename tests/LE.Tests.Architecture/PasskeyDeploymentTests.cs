using FluentAssertions;

namespace LE.Tests.Architecture;

/// <summary>
/// The API refuses to start without a passkey domain and origin, so every file that configures a deployed or
/// containerized API must set both.
/// </summary>
[Trait("Category", "Guardrail")]
public sealed class PasskeyDeploymentTests
{
    [Theory]
    [InlineData("ops/azure/modules/appservice.bicep")]
    [InlineData("ops/azure/modules/containerapps.bicep")]
    [InlineData("ops/digitalocean/app.yaml")]
    [InlineData("ops/local/docker-compose.apps.yml")]
    [InlineData("scripts/provision-isolated-stamp.ps1")]
    public void ApiDeploymentSetsThePasskeyDomainAndOrigin(string file)
    {
        var text = File.ReadAllText(Path.Combine(AssemblyReferences.RepoRoot, file));

        text.Should().Contain("Passkeys__ServerDomain");
        text.Should().Contain("Passkeys__Origins__0");
    }
}
