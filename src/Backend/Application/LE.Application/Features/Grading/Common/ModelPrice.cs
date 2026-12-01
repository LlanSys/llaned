namespace LE.Application.Features.Grading.Common;

/// <summary>US dollars per million input and output tokens, used for estimates.</summary>
public sealed record ModelPrice(decimal InputPerMillion, decimal OutputPerMillion)
{
    public decimal Cost(long inputTokens, long outputTokens)
    {
        return Math.Round(((Math.Max(0, inputTokens) * InputPerMillion) + (Math.Max(0, outputTokens) * OutputPerMillion)) / 1_000_000m, 6);
    }
}
