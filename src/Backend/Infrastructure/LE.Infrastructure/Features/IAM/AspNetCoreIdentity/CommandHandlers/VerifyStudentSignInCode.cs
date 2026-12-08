using LE.Application.Features.IAM.Users;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Users.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;

/// <summary>
/// Student sign-in, second step. The challenge resolves to an account only on the server; the code is checked by
/// the existing email-code Login flow, which also creates the session, access token and refresh token. Every
/// failure reads the same, so a decoy challenge cannot be told from a real one.
/// </summary>
internal sealed class VerifyStudentSignInCode(
    UserManager<AppUser> userManager,
    ICurrentTenantProvider tenant,
    ISender sender,
    IDistributedCache cache) : IRequestHandler<VerifyStudentSignInCodeCommand, AppResponse<LoginResponse>>
{
    public async Task<AppResponse<LoginResponse>> Handle(VerifyStudentSignInCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var request = command.Request;
        var key = CacheKeys.StudentSignInChallenge(StudentSignInChallenges.Hash(request.ChallengeId));
        var stored = await cache.GetStringAsync(key, cancellationToken).ConfigureAwait(false);
        var parts = stored?.Split(':', 2);

        if (parts is not { Length: 2 } || !Guid.TryParse(parts[0], out var tenantId) || tenantId != tenant.TenantId)
        {
            return AppResponses.Failure<LoginResponse>(StudentSignInChallenges.InvalidCode);
        }

        var user = await userManager.FindByIdAsync(parts[1]).ConfigureAwait(false);

        if (user is null || user.Kind != AccountKind.Student || user.TenantId != tenantId)
        {
            return AppResponses.Failure<LoginResponse>(StudentSignInChallenges.InvalidCode);
        }

        var verified = await sender.Send(new VerifyEmailOtpCommand(new VerifyEmailOtpRequest
        {
            UserId = user.Id,
            Code = request.Code,
            Purpose = "Login",
            DeviceFingerprint = request.DeviceFingerprint
        }, FromStudentSignIn: true), cancellationToken).ConfigureAwait(false);

        if (!verified.IsSuccess || verified.Data is null || string.IsNullOrEmpty(verified.Data.Token))
        {
            var tooMany = verified.Message?.Contains("Too many attempts", StringComparison.OrdinalIgnoreCase) == true;
            return AppResponses.Failure<LoginResponse>(tooMany ? "Too many attempts. Request a new code." : StudentSignInChallenges.InvalidCode);
        }

        await cache.RemoveAsync(key, cancellationToken).ConfigureAwait(false);
        var data = verified.Data;
        return AppResponses.Success("Signed in.", new LoginResponse(user.Id, user.FirstName, user.LastName, user.Email ?? string.Empty, false, false, true,
            data.Token, data.RefreshToken, data.SessionId, data.ExpiresAt, data.User, null));
    }
}
