namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>Stops a lecturer taking batches offline. Their current copies are revoked.</summary>
public sealed class OfflineBlockRequest
{
    public string UserId { get; set; } = string.Empty;

    public string? Reason
    {
        get; set;
    }
}
