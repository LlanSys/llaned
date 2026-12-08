namespace LE.Domain.Features.Review.Scripts.Entities;

/// <summary>What intake and grading say about one script. Without suggestions, every answer is marked by hand.</summary>
public sealed record ScriptReviewSource(
    Guid ScriptId,
    Guid StudentId,
    string? RegistrationNumber,
    int PageCount,
    Guid? GradeId,
    int SchemeVersion,
    decimal MaxMarks,
    IReadOnlyList<AnswerReviewSource> Answers);
