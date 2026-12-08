using LE.Domain.Features.Reporting.Common;

namespace LE.Domain.Features.Reporting.Results;

/// <summary>Grades from highest to lowest, and the pass mark. Each band runs up to the next one, so a valid scale has no gaps or overlaps.</summary>
public sealed record GradingScale(int PassMark, IReadOnlyList<GradeBand> Bands)
{
    public const int GradeMaxLength = 20;
    public const int MaxBands = 15;

    public const string DefaultLevel = "Degree";

    private static readonly GradingScale Degree = new(40, [new("A", 70), new("B", 60), new("C", 50), new("D", 40), new("E", 0)]);
    private static readonly GradingScale Postgraduate = new(50, [new("A", 70), new("B", 60), new("C", 50), new("E", 0)]);
    private static readonly GradingScale Diploma = new(40, [new("Distinction", 80), new("Credit", 60), new("Pass", 40), new("Fail", 0)]);

    /// <summary>Programme levels with a starting scale.</summary>
    public static IReadOnlyList<string> Levels { get; } = ["Certificate", "Diploma", DefaultLevel, "Postgraduate"];

    public static GradingScale StartingFor(string? level)
    {
        return level switch
        {
            "Postgraduate" => Postgraduate,
            "Diploma" or "Certificate" => Diploma,
            _ => Degree
        };
    }

    public string GradeFor(int mark)
    {
        return Bands.First(band => mark >= band.MinMark).Grade;
    }

    /// <summary>Returns the scale tidied and in order, or raises a <see cref="ReportingRuleException"/> saying what is wrong.</summary>
    public static GradingScale Validate(GradingScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        var bands = scale.Bands.Select(band => new GradeBand((band.Grade ?? string.Empty).Trim(), band.MinMark)).OrderByDescending(band => band.MinMark).ToList();

        if (bands.Count is < 2 or > MaxBands)
        {
            throw new ReportingRuleException($"A grade scale needs between 2 and {MaxBands} grades.");
        }

        if (bands.Any(band => band.Grade.Length is 0 or > GradeMaxLength))
        {
            throw new ReportingRuleException($"Each grade needs a name of up to {GradeMaxLength} characters.");
        }

        if (bands.Select(band => band.Grade).Distinct(StringComparer.OrdinalIgnoreCase).Count() != bands.Count)
        {
            throw new ReportingRuleException("Two grades have the same name.");
        }

        if (bands.Any(band => band.MinMark is < 0 or > 100))
        {
            throw new ReportingRuleException("Marks must be between 0 and 100.");
        }

        if (bands.Select(band => band.MinMark).Distinct().Count() != bands.Count)
        {
            throw new ReportingRuleException("Two grades start at the same mark.");
        }

        if (bands[^1].MinMark != 0)
        {
            throw new ReportingRuleException("The lowest grade must start at 0.");
        }

        if (scale.PassMark <= 0 || bands.All(band => band.MinMark != scale.PassMark))
        {
            throw new ReportingRuleException("The pass mark must be where one of the grades starts, and above 0.");
        }

        return new GradingScale(scale.PassMark, bands);
    }
}
