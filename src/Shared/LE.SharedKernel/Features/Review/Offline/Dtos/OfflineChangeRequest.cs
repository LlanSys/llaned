namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// One change made offline. Kind is SaveAnswer (with AnswerId, Mark, InternalReason and StudentComment) or ApproveScript.
/// ScriptRowVersion is the script's version the change was made on. A resend with the same IdempotencyKey is never
/// applied twice.
/// </summary>
public sealed class OfflineChangeRequest
{
    public Guid CheckoutId
    {
        get; set;
    }

    public string IdempotencyKey { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public Guid ScriptId
    {
        get; set;
    }

    public string ScriptRowVersion { get; set; } = string.Empty;

    public Guid? AnswerId
    {
        get; set;
    }

    public decimal? Mark
    {
        get; set;
    }

    public string? InternalReason
    {
        get; set;
    }

    public string? StudentComment
    {
        get; set;
    }
}
