namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>An enrolment. The term start is empty when its offering or term has been archived.</summary>
public sealed record StudentCourseForReporting(Guid OfferingId, DateOnly? TermStartsOn, bool IsActive);
