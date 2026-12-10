namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>Exchanges the one-time code. A browser that already has a device token sends it, so it keeps one device.</summary>
public sealed class ExchangeOfflineCodeRequest
{
    public string Code { get; set; } = string.Empty;

    public string? DeviceToken
    {
        get; set;
    }
}
