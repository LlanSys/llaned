using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Users.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;

internal sealed partial class ExternalIdentityConnection(
    UserManager<AppUser> users, SignInManager<AppUser> signIn, IHttpContextAccessor http, ICurrentTenantProvider scope,
    SsoCodeStore codes, ILogger<ExternalIdentityConnection> logger) : IExternalIdentityConnection
{
    public async Task<AppResponse<string>> StartAsync(ConnectExternalIdentityRequest request, CancellationToken cancellationToken)
    {
        var principal = http.HttpContext?.User;
        var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId) || principal?.FindFirstValue("session_id") is null
            || principal.HasClaim(claim => claim.Type is "support_grant_id" or "demo_workspace"))
        {
            return AppResponses.Failure<string>("Sign in to connect a provider.");
        }

        var user = await users.FindByIdAsync(userId).ConfigureAwait(false);

        if (user is null || user.Kind != AccountKind.Human || user.TenantId != scope.TenantId || !user.IsActive || user.IsDeleted || user.RequiresAdministratorSetup)
        {
            return AppResponses.Failure<string>("This account cannot connect a provider.");
        }

        var password = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true).ConfigureAwait(false);

        if (password.IsLockedOut)
        {
            return AppResponses.Failure<string>("Too many incorrect password attempts. Wait a few minutes, then try again.");
        }

        if (!password.Succeeded)
        {
            return AppResponses.Failure<string>("That password is incorrect. Enter the password for this account, not your Microsoft or Google password.");
        }

        return AppResponses.Success(await codes.IssueAsync(user, request.Provider, cancellationToken).ConfigureAwait(false));
    }

    public async Task<AppResponse<bool>> ConnectAsync(string ticket, string provider, string providerKey, CancellationToken cancellationToken)
    {
        var user = await codes.ConsumeAsync(ticket, provider, cancellationToken).ConfigureAwait(false);

        if (user is null || user.Kind != AccountKind.Human || user.RequiresAdministratorSetup)
        {
            return AppResponses.Failure<bool>("This connection request expired or is unavailable.");
        }

        var linked = await users.FindByLoginAsync(provider, providerKey).ConfigureAwait(false);

        if (linked is not null && linked.Id != user.Id)
        {
            return AppResponses.Failure<bool>("This external identity is already connected.");
        }

        if (linked is null && !(await users.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider)).ConfigureAwait(false)).Succeeded)
        {
            return AppResponses.Failure<bool>("This external identity could not be connected.");
        }

        LogProviderConnected(logger, user.Id, user.TenantId, provider);
        return AppResponses.Success(true);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Connected {Provider} to account {UserId} in workspace {TenantId}.")]
    private static partial void LogProviderConnected(ILogger logger, string userId, Guid tenantId, string provider);
}
