namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>The batch manifest: which published exam, what paper, where and when it was sat, and how many scripts to expect.</summary>
public sealed class CreateBatchRequest
{
    public Guid ExamId
    {
        get; set;
    }
    public string PaperKind { get; set; } = "Booklet";
    public string? Venue
    {
        get; set;
    }
    public DateOnly? SittingDate
    {
        get; set;
    }
    public int ExpectedScriptCount { get; set; } = 1;
}
