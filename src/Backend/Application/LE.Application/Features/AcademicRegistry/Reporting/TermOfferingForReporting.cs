namespace LE.Application.Features.AcademicRegistry.Reporting;

public sealed record TermOfferingForReporting(Guid OfferingId, Guid CourseId, string CourseCode, string CourseTitle);
