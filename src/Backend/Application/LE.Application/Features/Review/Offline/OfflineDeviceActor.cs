using LE.Application.Features.Review.Common;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// A device-token caller: the device, whether its lecturer's account is still active, and the review permissions the
/// lecturer holds now. Built from the live account on every call, never from the token.
/// </summary>
public sealed record OfflineDeviceActor(Guid DeviceId, bool AccountActive, ReviewActor Actor)
{
    public string UserId => Actor.UserId;
}
