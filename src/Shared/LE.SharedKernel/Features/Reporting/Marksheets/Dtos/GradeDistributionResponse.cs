namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

/// <summary>Grades highest first. The mean and pass rate count only students with a result, and are empty when there are none.</summary>
public sealed record GradeDistributionResponse(IReadOnlyList<GradeCountResponse> Grades, int WithResult, int WithoutResult, decimal? Mean, decimal? PassRate);
