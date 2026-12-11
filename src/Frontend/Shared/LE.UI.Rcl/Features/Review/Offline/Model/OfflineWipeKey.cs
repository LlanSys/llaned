namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// A device's wipe report key, kept outside the encrypted store. After five wrong PINs delete the store, the key still
/// lets the app tell the server that the device's copies are gone. It can do nothing else.
/// </summary>
public sealed record OfflineWipeKey(Guid DeviceId, Guid TenantId, string Key);
