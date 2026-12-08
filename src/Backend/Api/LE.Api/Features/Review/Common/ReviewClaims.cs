using System.Security.Claims;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Features.Review;

namespace LE.Api.Features.Review.Common;

internal static class ReviewClaims
{
    public static ReviewActor Actor(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");

        var permissions = user.FindAll("permission").Select(claim => claim.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new ReviewActor(userId, permissions.Contains(ReviewAccess.ManageAll), permissions.Contains(ReviewAccess.Mark),
            permissions.Contains(ReviewAccess.Moderate), permissions.Contains(ReviewAccess.Release));
    }
}
