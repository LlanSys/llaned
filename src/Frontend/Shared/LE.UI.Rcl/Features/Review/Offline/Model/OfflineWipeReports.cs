using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// Rules for the two ways a lecturer gets a batch back after losing the device that held it: the wipe report the
/// browser sends after five wrong PINs, and replacing their own unreachable copy from the Take Offline dialog.
/// </summary>
public static class OfflineWipeReports
{
    /// <summary>
    /// Whether the server's answer settles a wipe report, so the browser can forget the key. The server took it, or does
    /// not know the key and never will. Anything else (no connection, a busy server, a clash with a sync) is tried again.
    /// </summary>
    public static bool Settled(AppResponse<OfflineWipeReportResponse> response)
    {
        ArgumentNullException.ThrowIfNull(response);
        return response.IsSuccess || response.Error?.Type is ErrorType.NotFound or ErrorType.Validation;
    }

    /// <summary>The lecturer's own copy that stops them taking the batch here: active and not yet expired.</summary>
    public static OfflineCheckoutResponse? Holding(IEnumerable<OfflineCheckoutResponse> mine, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(mine);
        return mine.FirstOrDefault(copy => copy.Status == "Active" && copy.ExpiresAt > now);
    }

    /// <summary>Whether taking the batch offline was refused because the lecturer's own copy is active on another device.</summary>
    public static bool IsHeldElsewhere<T>(AppResponse<T> response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var message = response.Error?.Message ?? response.Message;
        return !response.IsSuccess && response.Error?.Type == ErrorType.Conflict
            && string.Equals(message, OfflineMarking.HeldElsewhere, StringComparison.Ordinal);
    }
}
