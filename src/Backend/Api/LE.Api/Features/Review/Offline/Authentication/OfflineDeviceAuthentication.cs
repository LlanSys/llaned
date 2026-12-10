using LE.SharedKernel.Features.Review.Offline;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace LE.Api.Features.Review.Offline.Authentication;

/// <summary>
/// The device-token scheme for offline marking. It is never a default scheme, so a device token authenticates nothing
/// but the endpoints that name <see cref="Policy"/>; those name only this scheme, so a bearer session is not accepted there.
/// </summary>
internal static class OfflineDeviceAuthentication
{
    public const string Scheme = OfflineMarking.DeviceScheme;
    public const string Policy = "OfflineDevice";
    public const string DeviceIdClaim = "offline_device_id";
    public const string AccountActiveClaim = "offline_account_active";

    public static IServiceCollection AddOfflineDeviceAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, OfflineDeviceAuthenticationHandler>(Scheme, _ => { });
        services.AddAuthorization(options => options.AddPolicy(Policy, policy =>
        {
            policy.AddAuthenticationSchemes(Scheme);
            policy.RequireAuthenticatedUser();
            policy.RequireClaim(DeviceIdClaim);
        }));

        return services;
    }
}
