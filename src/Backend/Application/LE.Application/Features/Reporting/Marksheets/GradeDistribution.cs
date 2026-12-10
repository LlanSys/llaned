using LE.Domain.Features.Reporting.Results;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Students per grade, the mean total and the pass rate. Students without a result count in neither.</summary>
public static class GradeDistribution
{
    public static GradeDistributionResponse Of(MarksheetResults results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var counts = results.Rows.Where(row => row.Grade is not null).GroupBy(row => row.Grade!).ToDictionary(group => group.Key, group => group.Count());

        // Highest grade first, following the scales the students were graded on.
        var grades = results.Scales.SelectMany(scale => scale.Bands).OrderByDescending(band => band.MinMark).Select(band => band.Grade).Distinct()
            .Select(grade => new GradeCountResponse(grade, counts.GetValueOrDefault(grade)))
            .ToList();

        var graded = results.Rows.Where(row => row.Total is not null).ToList();
        var passed = graded.Count(row => row.Status == nameof(ResultStatus.Pass));
        return new GradeDistributionResponse(grades, graded.Count, results.Rows.Count - graded.Count,
            graded.Count == 0 ? null : decimal.Round(graded.Average(row => (decimal)row.Total!.Value), 1, MidpointRounding.AwayFromZero),
            graded.Count == 0 ? null : decimal.Round(100m * passed / graded.Count, 1, MidpointRounding.AwayFromZero));
    }
}
