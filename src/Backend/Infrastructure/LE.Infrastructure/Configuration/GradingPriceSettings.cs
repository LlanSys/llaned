using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Grading:PricePerMTok:{model}. US dollars per million input and output tokens.</summary>
public sealed class GradingPriceSettings
{
    [Range(0.0, 10_000.0)]
    public decimal InputPerMillion
    {
        get; init;
    }

    [Range(0.0, 10_000.0)]
    public decimal OutputPerMillion
    {
        get; init;
    }
}
