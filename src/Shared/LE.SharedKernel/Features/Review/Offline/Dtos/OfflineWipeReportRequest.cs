namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// Five wrong PINs deleted everything on a device, its device token included. The wipe report key, kept outside the
/// encrypted store, tells the server so it can end that device's copies.
/// </summary>
public sealed class OfflineWipeReportRequest
{
    public string WipeKey { get; set; } = string.Empty;
}
