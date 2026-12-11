namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>Takes a batch offline. NoticeAccepted must be true the first time the lecturer does this.</summary>
public sealed class TakeOfflineRequest
{
    /// <summary>The review's id or its intake batch's id.</summary>
    public Guid BatchId
    {
        get; set;
    }

    /// <summary>What the lecturer calls this browser, for example "Chrome on my laptop".</summary>
    public string? DeviceLabel
    {
        get; set;
    }

    public bool NoticeAccepted
    {
        get; set;
    }

    /// <summary>
    /// Ends the lecturer's own active copy of this batch on another device and takes the batch here in one step. Changes
    /// that device has not synced are lost.
    /// </summary>
    public bool ReplaceOwnCopy
    {
        get; set;
    }
}
