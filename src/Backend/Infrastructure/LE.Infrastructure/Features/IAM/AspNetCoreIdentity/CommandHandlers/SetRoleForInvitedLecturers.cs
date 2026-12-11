using LE.Application.Features.IAM.Users.Commands;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.IAM.Authorization;
using LE.Infrastructure.Logging;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;

/// <summary>
/// An administrator approves a role for lecturers a registrar invites. Approving needs the same authority as giving
/// the role to someone directly, and only roles without administrator permissions qualify.
/// </summary>
internal sealed class SetRoleForInvitedLecturers(
    RoleManager<AppRole> roleManager,
    InvitedLecturerRoles lecturerRoles,
    IamDelegation delegation,
    ICurrentActorProvider actor,
    ILogger<SetRoleForInvitedLecturers> logger) : IRequestHandler<SetRoleForInvitedLecturersCommand, AppResponse<AdminRoleListResponse>>
{
    public async Task<AppResponse<AdminRoleListResponse>> Handle(SetRoleForInvitedLecturersCommand command, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(command.RoleId).ConfigureAwait(false);

        if (role is null || role.IsDeleted)
        {
            return AppResponses.NotFound<AdminRoleListResponse>("Role not found.");
        }

        if (command.Given)
        {
            if (!await lecturerRoles.IsEligibleAsync(role.Id, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<AdminRoleListResponse>(
                    "Only roles with permissions and without administrator permissions can be given to invited lecturers.");
            }

            if (!await delegation.CanChangeRolesAsync([], [role.Name!], cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<AdminRoleListResponse>("You can't give this role to people, so you can't give it to invited lecturers.");
            }
        }

        if (role.GivenToInvitedLecturers != command.Given)
        {
            role.GivenToInvitedLecturers = command.Given;
            var result = await roleManager.UpdateAsync(role).ConfigureAwait(false);

            if (!result.Succeeded)
            {
                return AppResponses.Failure<AdminRoleListResponse>("The role could not be updated. Please try again.");
            }

            SecurityLogDefinitions.LogSecurityEvent(logger, "InvitedLecturerRoleChanged", actor.ActorId,
                $"Role {role.Id} {(command.Given ? "given to" : "withdrawn from")} invited lecturers");
        }

        return AppResponses.Success(
            command.Given ? "Invited lecturers now get this role." : "Invited lecturers no longer get this role.",
            new AdminRoleListResponse(role.Id, role.Name ?? string.Empty, role.NormalizedName ?? string.Empty, 0, role.GivenToInvitedLecturers));
    }
}
