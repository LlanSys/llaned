using LE.Domain.Features.ControlPlane.Billing.Entities;

namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>Finds the rate for a day: the latest one dated on or before it, in either direction.</summary>
public sealed class ExchangeRateTable(IEnumerable<ExchangeRate> rates)
{
    /// <summary>An older rate still applies, but the screens warn about it.</summary>
    public const int FreshDays = 35;

    private readonly List<ExchangeRate> _rates = [.. rates];

    /// <summary>Null when no rate is known; callers must not treat that as one to one.</summary>
    public decimal? Convert(decimal amount, string from, string to, DateOnly day)
    {
        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return amount;
        }

        return Find(from, to, day) is not { } rate
            ? null
            : string.Equals(rate.FromCurrency, from, StringComparison.Ordinal) ? amount * rate.Rate : amount / rate.Rate;
    }

    public ExchangeRate? Find(string from, string to, DateOnly day)
    {
        return _rates.Where(rate => rate.AsOf <= day && (IsPair(rate, from, to) || IsPair(rate, to, from)))
            .OrderByDescending(rate => rate.AsOf)
            .ThenByDescending(rate => rate.CreatedAt)
            .FirstOrDefault();
    }

    private static bool IsPair(ExchangeRate rate, string from, string to)
    {
        return string.Equals(rate.FromCurrency, from, StringComparison.Ordinal) && string.Equals(rate.ToCurrency, to, StringComparison.Ordinal);
    }
}
