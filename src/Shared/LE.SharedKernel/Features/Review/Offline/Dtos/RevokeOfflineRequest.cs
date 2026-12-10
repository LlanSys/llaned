namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>Revokes an offline copy. Changes the device has not synced are lost.</summary>
public sealed class RevokeOfflineRequest
{
    public string? Reason
    {
        get; set;
    }
}
