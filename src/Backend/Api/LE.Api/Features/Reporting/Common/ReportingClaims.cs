using System.Security.Claims;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Features.Reporting;

namespace LE.Api.Features.Reporting.Common;

internal static class ReportingClaims
{
    public static ReportingActor Actor(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User context is not available.");

        var permissions = user.FindAll("permission").Select(claim => claim.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new ReportingActor(userId, permissions.Contains(ReportingAccess.ManageAll), permissions.Contains(ReportingAccess.Issue),
            permissions.Contains(ReportingAccess.Settings));
    }
}
