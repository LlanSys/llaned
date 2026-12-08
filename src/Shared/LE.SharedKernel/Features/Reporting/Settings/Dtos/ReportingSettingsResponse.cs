namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

/// <summary>The workspace's CAT weight, the courses and offerings that differ from it, and every grade scale.</summary>
public sealed record ReportingSettingsResponse(
    int CatPercent,
    string? RowVersion,
    IReadOnlyList<WeightingResponse> Weightings,
    IReadOnlyList<GradeScaleResponse> Scales,
    IReadOnlyList<ReportingTargetResponse> Courses,
    IReadOnlyList<ReportingTargetResponse> Programmes);
