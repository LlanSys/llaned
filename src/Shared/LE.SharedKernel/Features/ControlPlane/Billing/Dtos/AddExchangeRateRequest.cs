namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record AddExchangeRateRequest(
    string FromCurrency,
    string ToCurrency,
    decimal Rate,
    DateOnly AsOf,
    string Source);
