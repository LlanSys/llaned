namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A moderator's verdict (Agree or Query) on a sampled script. Query needs a comment. RowVersion is the batch's.</summary>
public sealed class RecordVerdictRequest
{
    public Guid ScriptId
    {
        get; set;
    }

    public string Verdict { get; set; } = string.Empty;

    public string? Comment
    {
        get; set;
    }

    public string RowVersion { get; set; } = string.Empty;
}
