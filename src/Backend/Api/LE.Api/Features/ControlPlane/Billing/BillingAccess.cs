using System.Security.Claims;
using LE.SharedKernel.Features.ControlPlane;

namespace LE.Api.Features.ControlPlane.Billing;

internal static class BillingAccess
{
    /// <summary>Costs, markups and margins are read by staff who may view margins and by those who set the prices.</summary>
    public static bool SeesMargins(ClaimsPrincipal user)
    {
        return PlatformAccess.Can(user, PlatformPermissions.ViewBillingMargins) || PlatformAccess.Can(user, PlatformPermissions.ManageBillingPrices);
    }
}
