namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record MonthlyCostResponse(
    Guid Id,
    DateOnly Month,
    string Kind,
    string Name,
    decimal Amount,
    string Currency,
    DateTimeOffset CreatedAt);
