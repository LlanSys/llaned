using LE.SharedKernel.Features.Review.Batches.Dtos;

namespace LE.SharedKernel.Features.Review.Scripts.Dtos;

/// <summary>
/// One script for marking or moderating. IsMarkedByHand means grading made no suggestions. Verdict is null when the
/// script is not in the current moderation sample.
/// </summary>
public sealed record ReviewScriptDetailResponse(
    Guid Id,
    Guid BatchReviewId,
    string RowVersion,
    string BatchRowVersion,
    string BatchStatus,
    string ExamTitle,
    string CourseCode,
    string? RegistrationNumber,
    string? StudentName,
    string Status,
    bool IsLate,
    bool IsLocked,
    bool HasNewGrade,
    bool IsMarkedByHand,
    decimal TotalMarks,
    decimal MaxMarks,
    int PageCount,
    IReadOnlyList<ReviewAnswerResponse> Answers,
    Guid? PreviousScriptId,
    Guid? NextScriptId,
    string? Verdict,
    string? VerdictComment,
    ReviewPermissionsResponse Permissions);
