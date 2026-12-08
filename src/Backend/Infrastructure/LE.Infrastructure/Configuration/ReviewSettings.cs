using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Review settings: the pass mark that bands scripts when the moderation sample is drawn.</summary>
public sealed class ReviewSettings
{
    public const string SectionName = "Review";

    [Range(0, 100)]
    public int PassMarkPercent { get; init; } = 40;
}
