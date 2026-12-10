using LE.Domain.Features.Review.Offline.Entities;
using LE.SharedKernel.Features.Review.Offline.Dtos;

namespace LE.Application.Features.Review.Offline;

internal static class OfflineStates
{
    public const string CopyNotFound = "Offline copy not found.";

    public static OfflineCheckoutStateResponse Of(OfflineCheckout checkout)
    {
        ArgumentNullException.ThrowIfNull(checkout);
        return new OfflineCheckoutStateResponse(checkout.Id, checkout.BatchReviewId, checkout.Status.ToString(), checkout.ExpiresAt, checkout.LastSyncAt,
            checkout.MustWipe, checkout.Reason);
    }
}
