namespace LE.Application.Features.AcademicRegistry.Reporting;

public sealed record ReportChoicesForReporting(IReadOnlyList<ReportingTarget> Programmes, IReadOnlyList<ReportingTerm> Terms);
