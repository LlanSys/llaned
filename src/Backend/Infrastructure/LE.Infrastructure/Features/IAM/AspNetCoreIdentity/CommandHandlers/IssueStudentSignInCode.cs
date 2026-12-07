using System.Security.Claims;
using LE.Application.Features.IAM.Users;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Users.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Authorization;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;

/// <summary>
/// Student sign-in, first step. The roster (read by the caller) is the authority, so the account's email is
/// confirmed and kept in step with it. The account gets only the automatic Student role, holds no staff seat and
/// has no password. Every path returns a challenge; the caller's answer never reveals what happened.
/// </summary>
internal sealed partial class IssueStudentSignInCode(
    UserManager<AppUser> userManager,
    RoleManager<AppRole> roleManager,
    ICurrentTenantProvider tenant,
    ISender sender,
    IDistributedCache cache,
    TimeProvider clock,
    ILogger<IssueStudentSignInCode> logger) : IRequestHandler<IssueStudentSignInCodeCommand, AppResponse<string>>
{
    public async Task<AppResponse<string>> Handle(IssueStudentSignInCodeCommand request, CancellationToken cancellationToken)
    {
        var challenge = StudentSignInChallenges.NewToken();
        var account = await ProvisionAsync(request, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.Success(challenge);
        }

        var sent = await sender.Send(new SendEmailOtpCommand(new SendEmailOtpRequest { UserId = account.Id, Purpose = "Login" }, FromServerFlow: true), cancellationToken)
            .ConfigureAwait(false);

        if (!sent.IsSuccess)
        {
            // Usually the resend cooldown: the code already sent stays valid, so the new challenge still works.
            LogCodeNotSent(logger, account.Id);
        }

        await cache.SetStringAsync(CacheKeys.StudentSignInChallenge(StudentSignInChallenges.Hash(challenge)), $"{tenant.TenantId:N}:{account.Id}",
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = StudentSignInChallenges.Lifetime }, cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(challenge);
    }

    private async Task<AppUser?> ProvisionAsync(IssueStudentSignInCodeCommand request, CancellationToken cancellationToken)
    {
        var tenantId = tenant.TenantId;
        var now = clock.GetUtcNow();

        if (tenantId == Guid.Empty || request.StudentId == Guid.Empty || string.IsNullOrWhiteSpace(request.Email))
        {
            return null;
        }

        var account = await userManager.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(user => user.TenantId == tenantId && user.StudentId == request.StudentId, cancellationToken).ConfigureAwait(false);

        if (account is not null && (account.Kind != AccountKind.Student || account.IsDeleted || !account.IsActive))
        {
            // A removed or disabled student account is not revived here; an administrator decides that.
            LogUnavailable(logger, account.Id);
            return null;
        }

        IdentityResult result;

        if (account is null)
        {
            account = AppUser.CreateStudentAccount(now, tenantId, request.StudentId, request.FullName, request.Email, ICurrentActorProvider.SystemActor);
            result = await userManager.CreateAsync(account).ConfigureAwait(false);
        }
        else
        {
            result = account.SyncStudentDetails(now, request.FullName, request.Email, ICurrentActorProvider.SystemActor)
                ? await userManager.UpdateAsync(account).ConfigureAwait(false)
                : IdentityResult.Success;
        }

        if (!result.Succeeded)
        {
            // Typically the roster email already belongs to another account in this workspace.
            LogProvisioningFailed(logger, request.StudentId, string.Join(", ", result.Errors.Select(error => error.Code)));
            return null;
        }

        return await EnsureStudentRoleAsync(account, tenantId).ConfigureAwait(false) ? account : null;
    }

    private async Task<bool> EnsureStudentRoleAsync(AppUser account, Guid tenantId)
    {
        var role = await roleManager.FindByNameAsync(StudentAccountAccess.RoleName).ConfigureAwait(false);

        if (role is null)
        {
            role = new AppRole
            {
                Id = Guid.CreateVersion7().ToString(),
                TenantId = tenantId,
                Name = StudentAccountAccess.RoleName,
                ModuleKey = StudentAccountAccess.ModuleKey,
                TemplateKey = StudentAccountAccess.TemplateKey,
                TemplateVersion = 1
            };

            if (!(await roleManager.CreateAsync(role).ConfigureAwait(false)).Succeeded)
            {
                // Another sign-in created it first.
                role = await roleManager.FindByNameAsync(StudentAccountAccess.RoleName).ConfigureAwait(false);
            }
        }

        if (role is null || !string.Equals(role.TemplateKey, StudentAccountAccess.TemplateKey, StringComparison.Ordinal))
        {
            LogRoleUnavailable(logger);
            return false;
        }

        var claims = await roleManager.GetClaimsAsync(role).ConfigureAwait(false);

        if (!claims.Any(claim => claim.Type == "permission" && claim.Value == StudentAccountAccess.Permission))
        {
            await roleManager.AddClaimAsync(role, new Claim("permission", StudentAccountAccess.Permission)).ConfigureAwait(false);
        }

        if (!await userManager.IsInRoleAsync(account, StudentAccountAccess.RoleName).ConfigureAwait(false)
            && !(await userManager.AddToRoleAsync(account, StudentAccountAccess.RoleName).ConfigureAwait(false)).Succeeded)
        {
            LogRoleUnavailable(logger);
            return false;
        }

        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "No new student sign-in code was sent to account {UserId}.")]
    private static partial void LogCodeNotSent(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Student account {UserId} is disabled, removed or not a student account; no code was sent.")]
    private static partial void LogUnavailable(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The student account for roster student {StudentId} could not be saved: {Codes}.")]
    private static partial void LogProvisioningFailed(ILogger logger, Guid studentId, string codes);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Student role could not be prepared; a workspace role named Student may belong to another template.")]
    private static partial void LogRoleUnavailable(ILogger logger);
}
