namespace LE.Application.Features.Reporting.Common;

/// <summary>The signed-in user for row-level checks: their identifier and the reporting permissions they hold.</summary>
public sealed record ReportingActor(string UserId, bool ManageAll, bool CanIssue, bool CanChangeSettings);
