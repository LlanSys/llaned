namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record InvoiceDeliveryResponse(
    string Recipient,
    string State,
    int Attempts,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt);
