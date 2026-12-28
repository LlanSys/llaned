namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>One unit of a currency in another on a day, with where it was read. A later entry for the same day replaces an earlier one.</summary>
public sealed class ExchangeRate
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string FromCurrency
    {
        get; init;
    }

    public required string ToCurrency
    {
        get; init;
    }

    public required decimal Rate
    {
        get; init;
    }

    public required DateOnly AsOf
    {
        get; init;
    }

    public required string Source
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
}
