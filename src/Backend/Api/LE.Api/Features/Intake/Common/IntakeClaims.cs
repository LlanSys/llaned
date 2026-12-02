using System.Security.Claims;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Features.Intake;

namespace LE.Api.Features.Intake.Common;

internal static class IntakeClaims
{
    public static IntakeActor Actor(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");

        var permissions = user.FindAll("permission").Select(claim => claim.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new IntakeActor(userId, permissions.Contains(IntakeAccess.ManageAll), permissions.Contains(IntakeAccess.Upload),
            permissions.Contains(IntakeAccess.Resolve), permissions.Contains(IntakeAccess.Windows));
    }
}
