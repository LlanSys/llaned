namespace LE.Application.Features.Review.Offline;

/// <summary>The device a token belongs to and its lecturer.</summary>
public sealed record OfflineDeviceIdentity(Guid DeviceId, string UserId);
