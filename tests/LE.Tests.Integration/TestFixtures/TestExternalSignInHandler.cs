using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Tests.Integration.TestFixtures;

/// <summary>
/// Stands in for the external sign-in cookie a provider leaves after validating its token. Request headers
/// X-Claim-* become token claims and X-State-* the protected sign-in state.
/// </summary>
internal sealed class TestExternalSignInHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : SignOutAuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string ClaimHeader = "X-Claim-";
    public const string StateHeader = "X-State-";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = Read(ClaimHeader).Select(item => new Claim(item.Key, item.Value));
        var properties = new AuthenticationProperties(Read(StateHeader).ToDictionary(item => item.Key, item => (string?)item.Value));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, properties, Scheme.Name)));
    }

    protected override Task HandleSignOutAsync(AuthenticationProperties? properties)
    {
        return Task.CompletedTask;
    }

    private IEnumerable<KeyValuePair<string, string>> Read(string prefix)
    {
        return Request.Headers.Where(header => header.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(header => KeyValuePair.Create(header.Key[prefix.Length..], header.Value.ToString()));
    }
}
