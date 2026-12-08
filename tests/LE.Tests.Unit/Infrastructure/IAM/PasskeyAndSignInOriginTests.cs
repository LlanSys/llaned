using LE.Domain.Shared.Contracts.Settings;
using LE.Infrastructure.Extensions;
using LE.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;

namespace LE.Tests.Unit.Infrastructure.IAM;

/// <summary>
/// Passkeys used to be hard-coded to localhost and Visual Studio ports, so registration failed from the Docker web
/// app and could never work on a real host. They now come from configuration, which must be complete, and each local
/// app can have its own *.localhost web host for separate passkeys.
/// </summary>
public sealed class PasskeyAndSignInOriginTests
{
    [Fact]
    public void EnabledPasskeysNeedADomainAndValidOrigins()
    {
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = true }));
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = true, ServerDomain = "llaned.example.ac.ke" }));
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "llaned.example.ac.ke",
            Origins = ["http://llaned.example.ac.ke"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "llaned.example.ac.ke",
            Origins = ["https://llaned.example.ac.ke"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "llaned.localhost",
            Origins = ["http://llaned.localhost:8191"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = false }));
    }

    [Theory]
    [InlineData("http://localhost:8191", true)]
    [InlineData("http://llaned.localhost:8191", true)]
    [InlineData("https://llaned.example.ac.ke", true)]
    [InlineData("http://llaned.example.ac.ke", false)]
    [InlineData("http://llaned.localhost:8191/iam", false)]
    public void ExternalSignInAcceptsHttpsOrLocalHttpOrigins(string origin, bool accepted)
    {
        Assert.Equal(accepted, DependencyInjection.IsExternalOrigin(origin));
    }

    [Theory]
    [InlineData("llaned.localhost", "llaned.localhost", true)]
    [InlineData("LlanEd.localhost", "llaned.localhost ", true)]
    [InlineData("localhost", "llaned.localhost", false)]
    [InlineData(null, "llaned.localhost", false)]
    [InlineData("", "llaned.localhost", false)]
    [InlineData("llaned.localhost", "", false)]
    public void PasskeyIsUsableOnlyOnTheDomainItRecorded(string? recorded, string configured, bool usable)
    {
        Assert.Equal(usable, PasskeyRelyingParty.IsUsableAt(recorded, configured));
    }

    [Fact]
    public void RecordedPasskeyDomainIsNormalized()
    {
        Assert.Equal("llaned.localhost", PasskeyRelyingParty.Normalize(" LlanEd.Localhost "));
        Assert.Null(PasskeyRelyingParty.Normalize("  "));
    }
}
