namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>Adds a script to the moderation sample. RowVersion is the batch's.</summary>
public sealed class AddToSampleRequest
{
    public Guid ScriptId
    {
        get; set;
    }

    public string RowVersion { get; set; } = string.Empty;
}
