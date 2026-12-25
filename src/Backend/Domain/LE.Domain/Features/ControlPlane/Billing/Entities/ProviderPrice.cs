namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// What a provider charges from a date: an input and an output price for each <see cref="PerQuantity"/> units (pages have
/// only an input price). A price change is a new row with a later start date; earlier rows stay as they were.
/// </summary>
public sealed class ProviderPrice
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Provider
    {
        get; init => field = ProviderPriceKeys.Normalize(value);
    }

    public required string Model
    {
        get; init => field = ProviderPriceKeys.NormalizeModel(value);
    }

    public required string Unit
    {
        get; init;
    }

    public decimal InputPrice
    {
        get; init;
    }

    public decimal OutputPrice
    {
        get; init;
    }

    public required int PerQuantity
    {
        get; init;
    }

    public required string Currency
    {
        get; init;
    }

    public DateTimeOffset EffectiveFrom
    {
        get; init;
    }

    /// <summary>Where the price was read, so it can be checked again.</summary>
    public string? Source
    {
        get; init;
    }
}
