using LE.Application.Features.IAM.Users.Commands;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Users.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.IAM.Authorization;
using LE.Infrastructure.Logging;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;

/// <summary>
/// Creates an invited lecturer's staff account. It goes through normal admission (<c>TenantUserStore</c>: seat limit,
/// per-workspace lock), is active with an unconfirmed email and no password, and gets only the roles an administrator
/// approved for invited lecturers. Students and existing accounts are refused, never reused or changed.
/// </summary>
internal sealed class CreateInvitedLecturerAccount(
    UserManager<AppUser> users,
    IIamUnitOfWork unitOfWork,
    ICurrentTenantProvider tenant,
    InvitedLecturerRoles lecturerRoles,
    ICurrentActorProvider actor,
    TimeProvider clock,
    ILogger<CreateInvitedLecturerAccount> logger) : IRequestHandler<CreateInvitedLecturerAccountCommand, AppResponse<string>>
{
    public async Task<AppResponse<string>> Handle(CreateInvitedLecturerAccountCommand command, CancellationToken cancellationToken)
    {
        var tenantId = tenant.TenantId;

        if (tenantId == Guid.Empty)
        {
            return AppResponses.Failure<string>("A workspace must be selected before inviting a lecturer.");
        }

        var email = command.Email.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        var normalizedName = users.NormalizeName(email);

        // Identity reservations include removed accounts within the workspace.
        var existing = await users.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(user => user.TenantId == tenantId
                && (user.NormalizedEmail == normalizedEmail || user.NormalizedUserName == normalizedName))
            .Select(user => new { user.Kind, user.IsDeleted, user.FirstName, user.LastName })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            return existing.Kind == AccountKind.Student
                ? Refused(LecturerInvitationErrors.Student, "This email belongs to a student, so it can't be invited as a lecturer.")
                : existing.IsDeleted
                    ? Refused(LecturerInvitationErrors.RemovedAccount,
                        "An account with this email was removed. Ask your administrator to restore it.")
                    : Refused(LecturerInvitationErrors.ExistingAccount,
                        $"{$"{existing.FirstName} {existing.LastName}".Trim()} already has an account.");
        }

        var roles = await lecturerRoles.GrantableNamesAsync(cancellationToken).ConfigureAwait(false);

        if (roles.Count == 0)
        {
            return Refused(LecturerInvitationErrors.NoRoles,
                "Your administrator hasn't chosen the roles invited lecturers get. Ask them to choose them under Roles.");
        }

        var now = clock.GetUtcNow();
        var account = AppUser.CreateAccount(now, tenantId, email, command.FirstName, command.LastName, email, null, actor.ActorId);
        account.IsActive = true;
        account.ActivatedAt = now;
        account.ActivatedBy = actor.ActorId;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                // Begin the IAM transaction before Identity saves the account or role membership.
                var created = await users.CreateAsync(account).ConfigureAwait(false);

                if (!created.Succeeded)
                {
                    throw new InvitationRefusedException(created.Errors.Any(error => error.Code == "TenantAccountLimitReached")
                        ? "This workspace has reached its user limit. Ask your administrator to free a seat."
                        : "The account could not be created. Check the name and email.");
                }

                if (!(await users.AddToRolesAsync(account, roles).ConfigureAwait(false)).Succeeded)
                {
                    throw new InvitationRefusedException("The lecturer roles could not be given. Please try again.");
                }

                var profile = AppUserProfile.Create(now, account.Id, null, null, email, actor.ActorId);
                await unitOfWork.AppUserProfileRepository.CreateAsync(profile, cancellationToken).ConfigureAwait(false);
                await unitOfWork.CompleteAsync(cancellationToken).ConfigureAwait(false);
                account.RaiseAppUserCreatedEvent(now);
                return true;
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (InvitationRefusedException refused)
        {
            // A refusal after Identity writes rolls back, then becomes an expected response.
            return AppResponses.Failure<string>(refused.Message);
        }

        SecurityLogDefinitions.LogSecurityEvent(logger, "LecturerInvited", actor.ActorId,
            $"Account {account.Id} created for an invited lecturer in workspace {tenantId} with {roles.Count} approved roles");

        return AppResponses.Success("Lecturer account created.", account.Id);
    }

    private static AppResponse<string> Refused(string code, string message)
    {
        return AppResponses.Failure<string>(new AppError(ErrorType.BusinessRule, code, message));
    }

    private sealed class InvitationRefusedException(string message) : Exception(message)
    {
    }
}
