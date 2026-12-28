namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record ExchangeRateResponse(
    Guid Id,
    string FromCurrency,
    string ToCurrency,
    decimal Rate,
    DateOnly AsOf,
    string Source,
    DateTimeOffset CreatedAt);
