namespace LE.Application.Features.Grading.Review;

/// <summary>
/// One script's grade. IsClean means it finished without review flags. IsUsable is false when the model gave no marks
/// (for example it declined), so the script is marked by hand.
/// </summary>
public sealed record GradeForReview(
    Guid GradeId,
    Guid ScriptId,
    int SchemeVersion,
    decimal MaxMarks,
    bool IsClean,
    bool IsUsable,
    IReadOnlyList<AnswerForReview> Answers);
