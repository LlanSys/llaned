namespace LE.Application.Features.Grading.Review;

/// <summary>A batch's current grades, whether any run has finished, and the scripts waiting to be graded again.</summary>
public sealed record GradesForReview(bool HasFinishedRun, IReadOnlyList<GradeForReview> Grades, IReadOnlySet<Guid> PendingScriptIds);
