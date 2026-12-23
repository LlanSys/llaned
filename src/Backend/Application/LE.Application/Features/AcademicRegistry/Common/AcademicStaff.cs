using LE.Application.Features.IAM.Users.Queries;
using LE.Domain.Features.AcademicRegistry.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Common;

/// <summary>Checks people against IAM's staff directory before the registry stores their identifier.</summary>
internal static class AcademicStaff
{
    /// <summary>
    /// Refuses anyone who isn't an active staff account in the current workspace: unknown identifiers, deactivated
    /// accounts, students and people in other workspaces.
    /// </summary>
    public static async Task EnsureActiveStaffAsync(this ISender sender, string userId, CancellationToken cancellationToken)
    {
        var reference = AcademicReference.RequireUserId(userId);
        var directory = await sender.Send(new ResolveStaffDirectoryQuery([reference]), cancellationToken).ConfigureAwait(false);

        if (directory.Data is not { Count: > 0 })
        {
            throw new AcademicRuleException("Choose an active staff member in this workspace.");
        }
    }
}
