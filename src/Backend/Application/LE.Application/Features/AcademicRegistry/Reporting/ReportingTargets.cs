namespace LE.Application.Features.AcademicRegistry.Reporting;

public sealed record ReportingTargets(IReadOnlyList<ReportingTarget> Courses, IReadOnlyList<ReportingTarget> Programmes);
