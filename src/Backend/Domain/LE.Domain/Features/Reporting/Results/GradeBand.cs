namespace LE.Domain.Features.Reporting.Results;

/// <summary>A grade and the lowest whole mark that earns it.</summary>
public sealed record GradeBand(string Grade, int MinMark);
