namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The part of a payment that covers an invoice. Taking it back adds a negative row. What no invoice uses is the client's credit.</summary>
public sealed class PaymentAllocation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid PaymentId
    {
        get; init;
    }

    public required Guid InvoiceId
    {
        get; init;
    }

    public required decimal Amount
    {
        get; init;
    }

    public required DateTimeOffset CreatedAt
    {
        get; init;
    }

    public required string CreatedBy
    {
        get; init;
    }
}
