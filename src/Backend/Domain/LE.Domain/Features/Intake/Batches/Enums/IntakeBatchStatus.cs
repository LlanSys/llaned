namespace LE.Domain.Features.Intake.Batches.Enums;

/// <summary>
/// Open (uploads allowed), Submitted (uploads closed), Processing, then ReadyForGrading or NeedsAttention. A
/// student submission window that closes with no submissions is Closed and is never graded.
/// </summary>
public enum IntakeBatchStatus
{
    Open = 1,
    Submitted = 2,
    Processing = 3,
    ReadyForGrading = 4,
    NeedsAttention = 5,
    Closed = 6
}
