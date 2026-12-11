using System.Security.Claims;
using LE.Api.Features.Review.Common;
using LE.Application.Features.Review.Offline;

namespace LE.Api.Features.Review.Offline.Authentication;

internal static class OfflineDeviceClaims
{
    public static OfflineDeviceActor Device(ClaimsPrincipal user)
    {
        if (!Guid.TryParse(user.FindFirstValue(OfflineDeviceAuthentication.DeviceIdClaim), out var deviceId))
        {
            throw new UnauthorizedAccessException("Device context is not available.");
        }

        var active = string.Equals(user.FindFirstValue(OfflineDeviceAuthentication.AccountActiveClaim), "true", StringComparison.Ordinal);
        return new OfflineDeviceActor(deviceId, active, ReviewClaims.Actor(user));
    }
}
