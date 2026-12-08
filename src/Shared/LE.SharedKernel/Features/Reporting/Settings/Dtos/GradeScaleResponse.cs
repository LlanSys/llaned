namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

/// <summary>A grade scale in use. Id and RowVersion are empty for a starting scale nobody has changed.</summary>
public sealed record GradeScaleResponse(
    Guid? Id,
    string Scope,
    string TargetKey,
    string Label,
    int PassMark,
    IReadOnlyList<GradeBandDto> Bands,
    string? RowVersion);
