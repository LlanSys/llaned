using LE.Domain.Features.Reporting.Results;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>A grade scale used on a marksheet, named after the level or programme it is for.</summary>
public sealed record MarksheetScale(string Name, int PassMark, IReadOnlyList<GradeBand> Bands);
