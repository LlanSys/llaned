using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>One line of an invoice, in the words the client reads.</summary>
public sealed class InvoiceItem
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid InvoiceId
    {
        get; init;
    }

    public required int Position
    {
        get; init;
    }

    public required InvoiceLineKind Kind
    {
        get; init;
    }

    public required string Description
    {
        get; init;
    }

    public decimal? Quantity
    {
        get; init;
    }

    public decimal? UnitPrice
    {
        get; init;
    }

    public required decimal Amount
    {
        get; init;
    }

    /// <summary>The period whose earlier charge an adjustment puts right.</summary>
    public Guid? AdjustsPeriodId
    {
        get; init;
    }

    /// <summary>The same line taken back, for a credit note.</summary>
    public InvoiceItem Negate()
    {
        return new InvoiceItem
        {
            Position = Position,
            Kind = Kind,
            Description = Description,
            Quantity = Quantity,
            UnitPrice = UnitPrice,
            Amount = -Amount,
            AdjustsPeriodId = AdjustsPeriodId
        };
    }
}
