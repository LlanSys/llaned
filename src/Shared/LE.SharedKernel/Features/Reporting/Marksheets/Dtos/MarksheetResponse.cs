using LE.SharedKernel.Features.Reporting.Settings.Dtos;

namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

/// <summary>
/// An offering's results as they stand now, and its issued copies, newest first. Fingerprint identifies these results;
/// issuing sends it back so nobody issues marks they have not seen.
/// </summary>
public sealed record MarksheetResponse(
    Guid OfferingId,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    int CatPercent,
    string WeightSource,
    WeightingResponse? OfferingWeighting,
    IReadOnlyList<MarksheetExamResponse> Exams,
    IReadOnlyList<MarksheetRowResponse> Rows,
    string Fingerprint,
    IReadOnlyList<IssuedMarksheetResponse> Issued,
    bool IsOutOfDate,
    bool CanIssue,
    bool CanChangeWeights,
    GradeDistributionResponse Distribution);
