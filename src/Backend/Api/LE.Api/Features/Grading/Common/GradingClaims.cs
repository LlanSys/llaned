using System.Security.Claims;
using LE.Application.Features.Grading.Common;
using LE.SharedKernel.Features.Grading;

namespace LE.Api.Features.Grading.Common;

internal static class GradingClaims
{
    public static GradingActor Actor(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");

        var permissions = user.FindAll("permission").Select(claim => claim.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new GradingActor(userId, permissions.Contains(GradingAccess.ManageAll), permissions.Contains(GradingAccess.Run));
    }
}
