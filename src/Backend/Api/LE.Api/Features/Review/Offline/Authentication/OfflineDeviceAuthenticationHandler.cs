using System.Security.Claims;
using System.Text.Encodings.Web;
using LE.Api.Middleware;
using LE.Application.Features.ControlPlane.Modules;
using LE.Application.Features.Review.Offline;
using LE.Domain.Features.IAM.Users.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Exceptions;
using LE.Persistence.Features.IAM.DataContext;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LE.Api.Features.Review.Offline.Authentication;

/// <summary>
/// Accepts <c>Authorization: OfflineDevice &lt;token&gt;</c>. The token is looked up by its hash in the request's workspace.
/// The lecturer's account and permissions are then read live, exactly as for a bearer session; an inactive account still
/// authenticates the device, without permissions, so the offline endpoints can tell it to wipe its copies.
/// </summary>
internal sealed class OfflineDeviceAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ISender sender,
    IamDBContext iam,
    IEffectiveModulePolicy modules,
    ICurrentTenantProvider tenant)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string Invalid = "The device token is not valid.";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        var prefix = OfflineDeviceAuthentication.Scheme + " ";

        if (!header.StartsWith(prefix, StringComparison.Ordinal))
        {
            return AuthenticateResult.NoResult();
        }

        var token = header[prefix.Length..].Trim();

        if (token.Length is 0 or > 128)
        {
            return AuthenticateResult.Fail(Invalid);
        }

        Guid tenantId;

        try
        {
            tenantId = tenant.TenantId;
        }
        catch (TenantNotResolvedException)
        {
            // Without a workspace there is nothing to look the token up in; the request is simply not authenticated.
            return AuthenticateResult.Fail(Invalid);
        }

        var found = await sender.Send(new FindOfflineDeviceQuery(token), Context.RequestAborted).ConfigureAwait(false);

        if (found is not { IsSuccess: true, Data: { } device })
        {
            return AuthenticateResult.Fail(Invalid);
        }

        var account = await LiveAccountAuthority.LoadAsync(iam, modules, device.UserId, tenantId, proxy: false, Context.RequestAborted).ConfigureAwait(false);
        var active = account is { EmailConfirmed: true, Kind: AccountKind.Human };

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, device.UserId),
            new("sub", device.UserId),
            new("tenant_id", tenantId.ToString()),
            new(OfflineDeviceAuthentication.DeviceIdClaim, device.DeviceId.ToString()),
            new(OfflineDeviceAuthentication.AccountActiveClaim, active ? "true" : "false")
        };

        if (active)
        {
            claims.AddRange(account!.Permissions.Select(key => new Claim("permission", key)));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}
