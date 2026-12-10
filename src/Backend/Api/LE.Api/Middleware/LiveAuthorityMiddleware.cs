using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using LE.Application.Features.ControlPlane.Modules;
using LE.Persistence.Features.IAM.DataContext;
using LE.Domain.Features.IAM.Users.Enums;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.IAM.Users.Authorization;

namespace LE.Api.Middleware;

internal sealed class LiveAuthorityMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IamDBContext iam, IEffectiveModulePolicy modules)
    {
        var ticket = context.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Ticket;

        if (ticket?.AuthenticationScheme != JwtBearerDefaults.AuthenticationScheme)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        var principal = context.User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var tenantId = Guid.Parse(principal.FindFirstValue("tenant_id")!);
        var proxy = principal.HasClaim("demo_workspace", "true") || principal.HasClaim(claim => claim.Type == "support_grant_id");
        var account = await LiveAccountAuthority.LoadAsync(iam, modules, userId, tenantId, proxy, context.RequestAborted).ConfigureAwait(false);

        if (account is null || !account.EmailConfirmed)
        {
            await Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "This account session is unavailable.")
                .ExecuteAsync(context).ConfigureAwait(false);

            return;
        }

        var claims = principal.Claims.Where(claim => !IsAuthorityClaim(claim.Type)).ToList();
        claims.Add(new Claim("mfa_enrolled", account.TwoFactorEnabled ? "true" : "false"));

        // The roster student behind a student account is read live, like roles; a token cannot name another student.
        if (account.Kind == AccountKind.Student && account.StudentId is { } studentId)
        {
            claims.Add(new Claim(StudentAccountAccess.StudentIdClaim, studentId.ToString()));
        }

        claims.AddRange(account.RoleNames.Select(name => new Claim(ClaimTypes.Role, name)));
        claims.AddRange(account.Permissions.Select(key => new Claim("permission", key)));

        if (account.IsPlatformStaff)
        {
            claims.Add(new Claim(PlatformAccess.StaffClaim, "true"));
        }

        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, principal.Identity!.AuthenticationType,
            ClaimTypes.Name, ClaimTypes.Role));

        await next(context).ConfigureAwait(false);
    }

    private static bool IsAuthorityClaim(string claimType)
    {
        return string.Equals(claimType, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, "role", StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, "roles", StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, "permission", StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, PlatformAccess.StaffClaim, StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, "mfa_enrolled", StringComparison.OrdinalIgnoreCase)
            || string.Equals(claimType, StudentAccountAccess.StudentIdClaim, StringComparison.OrdinalIgnoreCase);
    }
}
