namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>
/// One script for second marking. While Status is Open the second marker receives no first marks and everyone else no
/// second marks. The Can flags are the steps the signed-in user may take now. ProposedBy is First or Second.
/// </summary>
public sealed record SecondMarkingDetailResponse(
    Guid ScriptId,
    Guid BatchReviewId,
    string RowVersion,
    string ExamTitle,
    string CourseCode,
    string? RegistrationNumber,
    string? StudentName,
    string Status,
    string Outcome,
    int PageCount,
    decimal MaxMarks,
    decimal TolerancePercent,
    decimal? FirstTotal,
    decimal? SecondTotal,
    decimal? SettledTotal,
    string? MarkerId,
    string? ProposedBy,
    string? Reason,
    string? SettledBy,
    DateTimeOffset? SettledAt,
    IReadOnlyList<SecondMarkResponse> Answers,
    bool CanMark,
    bool CanPropose,
    bool CanAccept,
    bool CanSendToThirdMarker,
    bool CanDecide,
    Guid? PreviousScriptId,
    Guid? NextScriptId);
