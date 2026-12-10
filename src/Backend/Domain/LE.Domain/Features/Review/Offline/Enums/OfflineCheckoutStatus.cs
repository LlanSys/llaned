namespace LE.Domain.Features.Review.Offline.Enums;

public enum OfflineCheckoutStatus
{
    /// <summary>On a device, or waiting for the device to collect it with the one-time code.</summary>
    Active = 0,

    /// <summary>Not renewed in time. The device may sync what it has once; then the copy is returned.</summary>
    Expired = 1,

    /// <summary>Finished: the device synced and removed its copy, or an expired copy synced its last changes.</summary>
    Returned = 2,

    /// <summary>Access ended. The device is told to wipe the copy at its next connection.</summary>
    Revoked = 3
}
