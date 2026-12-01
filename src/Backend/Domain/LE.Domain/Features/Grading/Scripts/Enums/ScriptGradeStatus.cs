namespace LE.Domain.Features.Grading.Scripts.Enums;

/// <summary>Pending until graded; NeedsReview when any answer is flagged; Failed when grading could not finish.</summary>
public enum ScriptGradeStatus
{
    Pending = 1,
    Graded = 2,
    NeedsReview = 3,
    Failed = 4
}
