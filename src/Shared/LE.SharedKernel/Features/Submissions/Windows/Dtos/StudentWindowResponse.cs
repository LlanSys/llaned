namespace LE.SharedKernel.Features.Submissions.Windows.Dtos;

/// <summary>
/// A submission window as its student sees it. WindowStatus is Upcoming, Open, Late (the grace period) or Closed;
/// SubmissionStatus is NotSubmitted, Received, Checking, Accepted, Problem or Excluded.
/// </summary>
public sealed record StudentWindowResponse(
    Guid Id,
    Guid ExamId,
    string ExamTitle,
    string CourseCode,
    string CourseTitle,
    string TermName,
    DateTimeOffset OpensAt,
    DateTimeOffset DueAt,
    int GraceMinutes,
    DateTimeOffset ClosesAt,
    string WindowStatus,
    string SubmissionStatus,
    bool IsLate,
    DateTimeOffset? SubmittedAt,
    int UploadsUsed,
    int UploadsAllowed,
    bool CanUpload,
    bool CanDownloadBooklet);
