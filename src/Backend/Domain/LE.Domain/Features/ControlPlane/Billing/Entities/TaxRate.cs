namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>What a tax code charges from a day. A change is a new row; a later entry for the same day replaces an earlier one.</summary>
public sealed class TaxRate
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Code
    {
        get; init => field = NormalizeCode(value);
    }

    public required string Name
    {
        get; init;
    }

    public decimal Percent
    {
        get; init;
    }

    public required DateOnly EffectiveFrom
    {
        get; init;
    }

    public DateTimeOffset CreatedAt
    {
        get; init;
    }

    public required string CreatedBy
    {
        get; init;
    }

    /// <summary>The stored form of a tax code: trimmed and lowercase.</summary>
    public static string NormalizeCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return code.Trim().ToLowerInvariant();
    }

    public static TaxRate? For(IEnumerable<TaxRate> rates, string code, DateOnly day)
    {
        return rates.Where(rate => string.Equals(rate.Code, code, StringComparison.Ordinal) && rate.EffectiveFrom <= day)
            .OrderByDescending(rate => rate.EffectiveFrom)
            .ThenByDescending(rate => rate.CreatedAt)
            .FirstOrDefault();
    }
}
