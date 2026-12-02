namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>
/// The batch manifest: which published exam, what paper, where and when it was sat, and how many scripts to expect.
/// With Source StudentSubmission it opens a submission window instead: students upload their own scripts from
/// OpensAt, uploads after DueAt are late, and none are taken after the grace period.
/// </summary>
public sealed class CreateBatchRequest
{
    public string Source { get; set; } = "StaffUpload";

    public DateTimeOffset? OpensAt
    {
        get; set;
    }

    public DateTimeOffset? DueAt
    {
        get; set;
    }

    public int GraceMinutes
    {
        get; set;
    }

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
